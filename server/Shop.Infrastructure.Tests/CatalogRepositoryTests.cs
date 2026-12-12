// בדיקות אינטגרציה ל-CatalogRepository מול Postgres אמיתי (D-78, ‏D-99): כל מסנן, מלאי 0, ‏Limit, סדר וטעינת הקשרים.
// הבדיקות לא רצות כברירת מחדל: dotnet test --filter "Category=Integration", עם TEST_CONNECTION_STRING.
using Shop.Domain.Entities;
using Shop.Infrastructure.Repositories;
using Shop.Services.DTOs;

namespace Shop.Infrastructure.Tests;

[Trait("Category", "Integration")]
[Collection(DatabaseCollection.Name)]
public class CatalogRepositoryTests
{
    private readonly TestDatabaseFixture _fixture;
    private readonly TestCatalog _catalog;

    public CatalogRepositoryTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
        _catalog = fixture.Catalog;
    }

    // מריץ חיפוש עם context חדש, כמו בבקשה אמיתית, ומחזיר את שמות המוצרים לפי הסדר
    private async Task<List<string>> SearchNamesAsync(ProductQuery query)
    {
        List<Product> products = await SearchAsync(query);
        return products.Select(p => p.Name).ToList();
    }

    private async Task<List<Product>> SearchAsync(ProductQuery query)
    {
        await using var db = _fixture.CreateContext();
        var repository = new CatalogRepository(db);
        return await repository.SearchAsync(query, CancellationToken.None);
    }

    private static ProductQuery Query(int? categoryId = null, int? audienceId = null, List<int>? sizeIds = null,
        int? colorId = null, int? excludeColorId = null, decimal? minPriceExclusive = null,
        decimal? maxPrice = null, int limit = 10, float[]? queryVector = null)
    {
        return new ProductQuery(categoryId, audienceId, sizeIds, colorId, excludeColorId,
            minPriceExclusive, maxPrice, queryVector, limit);
    }

    [Fact]
    public async Task ChecklistQuery_ReturnsOnlyTheMatchingProduct()
    {
        // מהצ'קליסט: נעלי ספורט, נשים, לבן, 38, עד 300
        var names = await SearchNamesAsync(Query(
            categoryId: _catalog.Sneakers.Id,
            audienceId: _catalog.Women.Id,
            sizeIds: new List<int> { _catalog.Size38.Id },
            colorId: _catalog.White.Id,
            maxPrice: 300));

        Assert.Equal(new[] { _catalog.RunnerMatch.Name }, names);
    }

    [Fact]
    public async Task SoldOutInRequestedSizeAndColor_IsNotAMatch()
    {
        // מהצ'קליסט: מוצר שאזל במידה המבוקשת לא חוזר כהתאמה
        var names = await SearchNamesAsync(Query(
            sizeIds: new List<int> { _catalog.Size38.Id },
            colorId: _catalog.White.Id));

        Assert.DoesNotContain(_catalog.RunnerWhite38SoldOut.Name, names);
        Assert.DoesNotContain(_catalog.RunnerAllSoldOut.Name, names);
    }

    [Fact]
    public async Task SizeAndColor_MustBeOnTheSameVariant()
    {
        // יש לו לבן (ב-37) ויש לו 38 (בשחור), אבל אין לבן ב-38
        var names = await SearchNamesAsync(Query(
            sizeIds: new List<int> { _catalog.Size38.Id },
            colorId: _catalog.White.Id));

        Assert.DoesNotContain(_catalog.RunnerWhiteAndSizeOnDifferentVariants.Name, names);
        Assert.Equal(
            new[] { _catalog.ShirtWhite38.Name, _catalog.RunnerForMen.Name, _catalog.RunnerMatch.Name,
                    _catalog.RunnerExpensive.Name },
            names);
    }

    [Fact]
    public async Task NoFilters_ReturnsEveryProductWithStock_CheapestFirst()
    {
        var names = await SearchNamesAsync(Query());

        // RunnerAllSoldOut לא חוזר, כי אין לו שום וריאנט במלאי
        Assert.Equal(
            new[] { _catalog.ShirtWhite38.Name, _catalog.RunnerForMen.Name, _catalog.RunnerMatch.Name,
                    _catalog.RunnerWhiteAndSizeOnDifferentVariants.Name, _catalog.RunnerWhite38SoldOut.Name,
                    _catalog.RunnerExpensive.Name },
            names);
    }

    [Fact]
    public async Task Category_Filters()
    {
        var names = await SearchNamesAsync(Query(categoryId: _catalog.Shirts.Id));

        Assert.Equal(new[] { _catalog.ShirtWhite38.Name }, names);
    }

    [Fact]
    public async Task Audience_Filters()
    {
        var names = await SearchNamesAsync(Query(audienceId: _catalog.Men.Id));

        Assert.Equal(new[] { _catalog.RunnerForMen.Name }, names);
    }

    [Fact]
    public async Task MaxPrice_IsInclusive()
    {
        var names = await SearchNamesAsync(Query(maxPrice: 250));

        // 250 בדיוק נכלל
        Assert.Equal(
            new[] { _catalog.ShirtWhite38.Name, _catalog.RunnerForMen.Name, _catalog.RunnerMatch.Name },
            names);
    }

    [Fact]
    public async Task MinPriceExclusive_IsExclusive()
    {
        var names = await SearchNamesAsync(Query(minPriceExclusive: 250));

        // 250 בדיוק לא נכלל (בשימוש החלופה PRICE_ABOVE_MAX, כרטיס 1.6)
        Assert.Equal(
            new[] { _catalog.RunnerWhiteAndSizeOnDifferentVariants.Name, _catalog.RunnerWhite38SoldOut.Name,
                    _catalog.RunnerExpensive.Name },
            names);
    }

    [Fact]
    public async Task Color_Filters_OnlyInStock()
    {
        var names = await SearchNamesAsync(Query(colorId: _catalog.White.Id));

        // RunnerWhite38SoldOut לא חוזר: הלבן היחיד שלו במלאי 0
        Assert.Equal(
            new[] { _catalog.ShirtWhite38.Name, _catalog.RunnerForMen.Name, _catalog.RunnerMatch.Name,
                    _catalog.RunnerWhiteAndSizeOnDifferentVariants.Name, _catalog.RunnerExpensive.Name },
            names);
    }

    [Fact]
    public async Task ExcludeColor_ReturnsProductsWithAnotherColorInStock()
    {
        var names = await SearchNamesAsync(Query(excludeColorId: _catalog.White.Id));

        // רק מוצרים שיש להם וריאנט במלאי בצבע שאינו לבן (בשימוש החלופה OTHER_COLOR, כרטיס 1.6)
        Assert.Equal(
            new[] { _catalog.RunnerMatch.Name, _catalog.RunnerWhiteAndSizeOnDifferentVariants.Name,
                    _catalog.RunnerWhite38SoldOut.Name },
            names);
    }

    [Fact]
    public async Task SizeIds_AcceptsSeveralSizes()
    {
        // כמה מידות, כמו שהחלופה SIZE_NEARBY תשלח (כרטיס 1.6)
        var names = await SearchNamesAsync(Query(
            sizeIds: new List<int> { _catalog.Size37.Id, _catalog.Size39.Id }));

        Assert.Equal(
            new[] { _catalog.RunnerMatch.Name, _catalog.RunnerWhiteAndSizeOnDifferentVariants.Name },
            names);
    }

    [Fact]
    public async Task Limit_ReturnsTheCheapestOnly()
    {
        var names = await SearchNamesAsync(Query(limit: 2));

        Assert.Equal(new[] { _catalog.ShirtWhite38.Name, _catalog.RunnerForMen.Name }, names);
    }

    [Fact]
    public async Task Search_LoadsCategoryAudienceAndAllVariants()
    {
        // Services צריך את כל הווריאנטים, גם עם מלאי 0, כדי לחשב availableSizes ו-availableColors
        List<Product> products = await SearchAsync(Query(
            sizeIds: new List<int> { _catalog.Size38.Id },
            colorId: _catalog.Black.Id,
            maxPrice: 280,
            minPriceExclusive: 270));

        Product product = Assert.Single(products);
        Assert.Equal(_catalog.RunnerWhite38SoldOut.Name, product.Name);
        Assert.Equal("נעלי ספורט", product.Category.Name);
        Assert.Equal("נשים", product.Audience.Name);
        Assert.Equal(2, product.Variants.Count);
        var whiteVariant = product.Variants.Single(v => v.Color.Name == "לבן");
        Assert.Equal("38", whiteVariant.Size.Name);
        Assert.Equal(0, whiteVariant.Stock);
    }

    [Fact]
    public async Task GetDetails_ReturnsAllVariantsIncludingStockZero()
    {
        await using var db = _fixture.CreateContext();
        var repository = new CatalogRepository(db);

        Product? product = await repository.GetDetailsAsync(_catalog.RunnerAllSoldOut.Id, CancellationToken.None);

        Assert.NotNull(product);
        Assert.Equal("נעלי ספורט", product.Category.Name);
        Assert.Equal("נשים", product.Audience.Name);
        Assert.Equal(2, product.Variants.Count);
        Assert.All(product.Variants, v => Assert.Equal(0, v.Stock));
        Assert.All(product.Variants, v => Assert.NotNull(v.Size));
        Assert.All(product.Variants, v => Assert.NotNull(v.Color));
    }

    [Fact]
    public async Task GetDetails_UnknownId_ReturnsNull()
    {
        await using var db = _fixture.CreateContext();
        var repository = new CatalogRepository(db);

        Product? product = await repository.GetDetailsAsync(999_999, CancellationToken.None);

        Assert.Null(product);
    }

    // ---------- דירוג לפי text (כרטיס 2.1, ‏D-08, ‏D-114) ----------

    [Fact]
    public async Task WithVector_NearestFirst_ProductWithoutEmbeddingLast()
    {
        // בלי מסננים: הסדר לפי מרחק cosine ולא לפי מחיר. Split בלי embedding יוצא אחרון (D-115)
        var names = await SearchNamesAsync(Query(queryVector: TestCatalog.RankingQueryVector));

        Assert.Equal(new[]
        {
            _catalog.RunnerExpensive.Name,
            _catalog.RunnerForMen.Name,
            _catalog.ShirtWhite38.Name,
            _catalog.RunnerMatch.Name,
            _catalog.RunnerWhite38SoldOut.Name,
            _catalog.RunnerWhiteAndSizeOnDifferentVariants.Name
        }, names);
    }

    [Fact]
    public async Task WithVector_FiltersApplyBeforeRanking()
    {
        // פריט 4 בצ'קליסט: הקרוב ביותר (Expensive, ‏350) נופל בגלל המחיר, וזה שאזל לא חוזר.
        // הסינון ב-WHERE קודם, והדירוג רק על מה שנשאר (D-08)
        var names = await SearchNamesAsync(Query(
            audienceId: _catalog.Women.Id,
            maxPrice: 300,
            queryVector: TestCatalog.RankingQueryVector));

        Assert.Equal(new[]
        {
            _catalog.ShirtWhite38.Name,
            _catalog.RunnerMatch.Name,
            _catalog.RunnerWhite38SoldOut.Name,
            _catalog.RunnerWhiteAndSizeOnDifferentVariants.Name
        }, names);
    }

    [Fact]
    public async Task WithVector_AudienceFilter_ReturnsOnlyThatAudience()
    {
        // פריט 3 בצ'קליסט, הצד של המסד: עם קהל "גברים" חוזרים רק מוצרים לגברים
        var names = await SearchNamesAsync(Query(
            audienceId: _catalog.Men.Id,
            queryVector: TestCatalog.RankingQueryVector));

        Assert.Equal(new[] { _catalog.RunnerForMen.Name }, names);
    }

    [Fact]
    public async Task WithVector_SizeAndColorOnSameVariant_StillRequired()
    {
        // מסנן המלאי, המידה והצבע נשמר גם כשיש דירוג (פריט 4 בצ'קליסט)
        var names = await SearchNamesAsync(Query(
            categoryId: _catalog.Sneakers.Id,
            audienceId: _catalog.Women.Id,
            sizeIds: new List<int> { _catalog.Size38.Id },
            colorId: _catalog.White.Id,
            maxPrice: 300,
            queryVector: TestCatalog.RankingQueryVector));

        Assert.Equal(new[] { _catalog.RunnerMatch.Name }, names);
    }

    [Fact]
    public async Task WithVector_LimitTakesTheNearest_NotTheCheapest()
    {
        // Limit חל אחרי הדירוג: שני הקרובים, ולא שני הזולים (ההפך מ-Limit_ReturnsTheCheapestOnly)
        var names = await SearchNamesAsync(Query(limit: 2, queryVector: TestCatalog.RankingQueryVector));

        Assert.Equal(new[] { _catalog.RunnerExpensive.Name, _catalog.RunnerForMen.Name }, names);
    }

    // ---------- כרטיסים (כרטיס 2.4) ----------

    [Fact]
    public async Task GetByIdsAsync_ReturnsOnlyTheRequestedProducts_WithVariants()
    {
        await using var db = _fixture.CreateContext();
        var repository = new CatalogRepository(db);

        // 999999 does not exist: it is simply missing from the result
        List<Product> products = await repository.GetByIdsAsync(
            new List<int> { _catalog.ShirtWhite38.Id, _catalog.RunnerMatch.Id, 999999 }, CancellationToken.None);

        Assert.Equal(
            new[] { _catalog.RunnerMatch.Id, _catalog.ShirtWhite38.Id }.OrderBy(id => id),
            products.Select(p => p.Id).OrderBy(id => id));   // the order is not guaranteed, so sort to compare

        // Variants are loaded with Size and Color, so the cards can list sizes and colors
        Product runner = products.Single(p => p.Id == _catalog.RunnerMatch.Id);
        Assert.NotEmpty(runner.Variants);
        Assert.All(runner.Variants, v =>
        {
            Assert.NotNull(v.Size);
            Assert.NotNull(v.Color);
        });
    }

    [Fact]
    public async Task GetByIdsAsync_EmptyList_ReturnsEmpty()
    {
        await using var db = _fixture.CreateContext();
        var repository = new CatalogRepository(db);

        List<Product> products = await repository.GetByIdsAsync(new List<int>(), CancellationToken.None);

        Assert.Empty(products);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllProducts_ById()
    {
        await using var db = _fixture.CreateContext();
        var repository = new CatalogRepository(db);

        List<Product> products = await repository.GetAllAsync(CancellationToken.None);

        // All 7 seeded products, also the one that is all sold out (the catalog shows everything)
        Assert.Equal(7, products.Count);
        Assert.Contains(products, p => p.Id == _catalog.RunnerAllSoldOut.Id);
        Assert.Equal(products.Select(p => p.Id).OrderBy(id => id), products.Select(p => p.Id));
    }
}
