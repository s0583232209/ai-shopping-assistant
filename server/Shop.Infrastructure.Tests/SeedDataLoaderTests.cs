// בדיקות ל-SeedDataLoader: טעינת הקטלוג האמיתי מ-SeedData.json, ושלב השלמת ה-embeddings (D-115, ‏P-14).
// שירות ה-embeddings מזויף: Cohere לא נקרא באמת.
// מסד נפרד, shop_test_seed: ‏TestDatabaseFixture מוחק את shop_test, ומחלקות בדיקה רצות במקביל.
// כל בדיקה מוחקת את shop_test_seed ומתחילה ממסד ריק. בתוך המחלקה הבדיקות רצות אחת אחרי השנייה.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Shop.Domain.Entities;
using Shop.Infrastructure.Data;
using Shop.Infrastructure.Tests.Fakes;
using Shop.Services.Exceptions;

namespace Shop.Infrastructure.Tests;

public class SeedDataLoaderTests
{
    private const string SeedTestDatabaseName = "shop_test_seed";
    private const int CatalogProductCount = 30;   // CATALOG.md

    // ---------- בדיקת יחידה, בלי מסד ----------

    [Fact]
    public void BuildEmbeddingText_HasNameDescriptionCategoryAndAudience()
    {
        var product = new Product
        {
            Name = "שמלת ערב ארוכה",
            Description = "שמלה לחתונות.",
            Category = new Category { Name = "שמלות" },
            Audience = new Audience { Name = "נשים" }
        };

        string text = SeedDataLoader.BuildEmbeddingText(product);

        // P-13 בפורמט שאושר בכרטיס 2.1: בלי צבעים ובלי מידות
        Assert.Equal("שמלת ערב ארוכה. שמלה לחתונות. שמלות, נשים.", text);
    }

    // ---------- בדיקות אינטגרציה, מול Postgres ----------

    [Fact]
    [Trait("Category", "Integration")]
    public async Task EmptyDatabase_SeedsCatalog_AndEmbedsAllProductsInOneCall()
    {
        await using AppDbContext db = await CreateEmptyDatabaseAsync();
        var embedding = new FakeEmbeddingService();

        await CreateLoader(db, embedding).RunAsync();

        // קריאה אחת עם כל 30 המוצרים (P-14)
        IReadOnlyList<string> texts = Assert.Single(embedding.DocumentCalls);
        Assert.Equal(CatalogProductCount, texts.Count);
        Assert.Contains(texts, t => t.StartsWith("נעל ריצה קלה. ") && t.EndsWith("נעלי ספורט, נשים."));

        await using AppDbContext check = CreateContext();
        List<Product> products = await check.Products.AsNoTracking().ToListAsync();
        Assert.Equal(CatalogProductCount, products.Count);
        Assert.All(products, p => Assert.Equal(1024, p.Embedding!.Length));
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task CohereUnavailable_ServerStillSeeds_AndNextStartupFillsWithoutDuplicates()
    {
        await using AppDbContext db = await CreateEmptyDatabaseAsync();

        // עלייה ראשונה: Cohere לא זמין. אין חריגה, והמוצרים נשמרים בלי embedding (D-115)
        var down = new FakeEmbeddingService { ThrowOnCall = new EmbeddingUnavailableException("Cohere timeout") };
        await CreateLoader(db, down).RunAsync();

        await using (AppDbContext check = CreateContext())
        {
            List<Product> products = await check.Products.AsNoTracking().ToListAsync();
            Assert.Equal(CatalogProductCount, products.Count);
            Assert.All(products, p => Assert.Null(p.Embedding));
        }

        // עלייה שנייה: Cohere חזר. כל המוצרים מתמלאים, ולא נטען קטלוג נוסף
        var up = new FakeEmbeddingService();
        await using AppDbContext secondStartup = CreateContext();
        await CreateLoader(secondStartup, up).RunAsync();

        Assert.Equal(CatalogProductCount, Assert.Single(up.DocumentCalls).Count);
        await using (AppDbContext check = CreateContext())
        {
            List<Product> products = await check.Products.AsNoTracking().ToListAsync();
            Assert.Equal(CatalogProductCount, products.Count);
            Assert.All(products, p => Assert.NotNull(p.Embedding));
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task AllEmbeddingsFilled_NextStartup_DoesNotCallEmbeddings()
    {
        await using AppDbContext db = await CreateEmptyDatabaseAsync();
        await CreateLoader(db, new FakeEmbeddingService()).RunAsync();

        var secondRun = new FakeEmbeddingService();
        await using AppDbContext secondStartup = CreateContext();
        await CreateLoader(secondStartup, secondRun).RunAsync();

        // עלייה רגילה: אין מה להשלים, ולכן אין קריאה (ואין עלות)
        Assert.Empty(secondRun.DocumentCalls);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task OtherException_StopsStartup()
    {
        // רק "Cohere לא זמין" נבלע. באג אחר עוצר את העלייה, כמו לפני הכרטיס
        await using AppDbContext db = await CreateEmptyDatabaseAsync();
        var broken = new FakeEmbeddingService { ThrowOnCall = new InvalidOperationException("bug") };

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateLoader(db, broken).RunAsync());
    }

    // ---------- עזרים ----------

    private static SeedDataLoader CreateLoader(AppDbContext db, FakeEmbeddingService embedding)
    {
        return new SeedDataLoader(db, embedding, NullLogger<SeedDataLoader>.Instance);
    }

    // מסד ריק לגמרי, בלי מיגרציות: RunAsync מריץ אותן בעצמו, כמו בעליית השרת
    private static async Task<AppDbContext> CreateEmptyDatabaseAsync()
    {
        AppDbContext db = CreateContext();
        await db.Database.EnsureDeletedAsync();
        return db;
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(SeedConnectionString(), npgsql => npgsql.UseVector())
            .Options;
        return new AppDbContext(options);
    }

    // אותו שרת כמו TEST_CONNECTION_STRING, אבל מסד בשם קבוע shop_test_seed, כך שאי אפשר למחוק מסד אחר בטעות
    private static string SeedConnectionString()
    {
        string? connectionString = Environment.GetEnvironmentVariable(TestDatabaseFixture.ConnectionStringVariable);
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException(
                $"Set {TestDatabaseFixture.ConnectionStringVariable} to the 'shop_test' database on the docker compose Postgres.");
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString) { Database = SeedTestDatabaseName };
        return builder.ConnectionString;
    }
}
