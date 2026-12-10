// בדיקות ל-SearchProductsTool: הפענוח מ-JSON, והוולידציה של limit, ‏maxPrice ו-strict (D-100).
// ה-Tool רץ עם ProductSearchService אמיתי ו-Repository מזויף, כמו שהוא רץ בייצור, רק בלי מסד.
using System.Text.Json;
using Shop.Services.Classes;
using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Tests.Fakes;
using Shop.Services.Tools;

namespace Shop.Services.Tests;

public class SearchProductsToolTests
{
    private static (SearchProductsTool Tool, FakeCatalogRepository Repository) Create()
    {
        CatalogLookups lookups = LookupTestData.Create();
        var products = new List<Shop.Domain.Entities.Product> { ProductTestData.CreateShirt(lookups) };
        var repository = new FakeCatalogRepository(lookups, products);
        var service = TestServices.CreateSearchService(repository);
        return (new SearchProductsTool(service), repository);
    }

    private static JsonElement Json(string json)
    {
        return JsonDocument.Parse(json).RootElement;
    }

    [Fact]
    public async Task CamelCaseJson_IsMappedToTheQuery()
    {
        // השמות ב-JSON הם כמו בסכמה שהמודל רואה (camelCase)
        var (tool, repository) = Create();

        await tool.ExecuteAsync(
            Json("""{ "category": "גופיות", "audience": "נשים", "size": "S", "color": "לבן", "maxPrice": 300 }"""),
            CancellationToken.None);

        ProductQuery query = repository.LastQuery!;
        Assert.Equal(2, query.CategoryId);
        Assert.Equal(1, query.AudienceId);
        Assert.Equal(new[] { 3 }, query.SizeIds!);
        Assert.Equal(2, query.ColorId);
        Assert.Equal(300, query.MaxPrice);
    }

    [Fact]
    public async Task Result_IsSearchResultDto()
    {
        var (tool, _) = Create();

        object result = await tool.ExecuteAsync(Json("{}"), CancellationToken.None);

        var searchResult = Assert.IsType<SearchResultDto>(result);
        Assert.Single(searchResult.Matches);
    }

    [Fact]
    public async Task NoLimit_DefaultFiveIsSent()
    {
        var (tool, repository) = Create();

        await tool.ExecuteAsync(Json("{}"), CancellationToken.None);

        Assert.Equal(5, repository.LastQuery!.Limit);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public async Task LimitInRange_IsSent(int limit)
    {
        var (tool, repository) = Create();

        await tool.ExecuteAsync(Json($$"""{ "limit": {{limit}} }"""), CancellationToken.None);

        Assert.Equal(limit, repository.LastQuery!.Limit);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(-1)]
    public async Task LimitOutOfRange_ThrowsInvalidValue(int limit)
    {
        // מחוץ לטווח מחזירים 400 ולא מתקנים בשקט, כדי שהמודל ידע (D-100)
        var (tool, repository) = Create();

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => tool.ExecuteAsync(Json($$"""{ "limit": {{limit}} }"""), CancellationToken.None));

        Assert.Equal("INVALID_VALUE", ex.Error);
        Assert.Equal("limit", ex.Field);
        Assert.Null(repository.LastQuery);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    public async Task MaxPriceNotPositive_ThrowsInvalidValue(string maxPrice)
    {
        var (tool, repository) = Create();

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => tool.ExecuteAsync(Json($$"""{ "maxPrice": {{maxPrice}} }"""), CancellationToken.None));

        Assert.Equal("INVALID_VALUE", ex.Error);
        Assert.Equal("maxPrice", ex.Field);
        Assert.Null(repository.LastQuery);
    }

    [Theory]
    [InlineData("brand")]
    [InlineData("Size")]   // התאמה מדויקת: הקוד לא מנחש (D-01)
    public async Task InvalidStrict_ThrowsInvalidStrictWithAllowed(string value)
    {
        var (tool, repository) = Create();

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => tool.ExecuteAsync(Json($$"""{ "strict": ["price", "{{value}}"] }"""), CancellationToken.None));

        Assert.Equal("INVALID_STRICT", ex.Error);
        Assert.Equal("strict", ex.Field);
        Assert.Equal(new[] { "size", "price", "color" }, ex.Allowed!);
        Assert.Null(repository.LastQuery);
    }

    [Fact]
    public async Task ValidStrict_IsAccepted()
    {
        // strict עוד לא משפיע (1.6), אבל ערך תקין לא נדחה (D-100)
        var (tool, repository) = Create();

        await tool.ExecuteAsync(Json("""{ "strict": ["size", "price", "color"] }"""), CancellationToken.None);

        Assert.NotNull(repository.LastQuery);
    }

    [Fact]
    public async Task UnknownColor_ThrowsWithAllowedColors()
    {
        // מהצ'קליסט: צבע שלא קיים מחזיר 400 עם רשימת הצבעים החוקיים
        var (tool, _) = Create();

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => tool.ExecuteAsync(Json("""{ "color": "ורוד" }"""), CancellationToken.None));

        Assert.Equal("INVALID_VALUE", ex.Error);
        Assert.Equal("color", ex.Field);
        Assert.Equal(new[] { "שחור", "לבן" }, ex.Allowed!);
    }

    [Fact]
    public async Task TextInJson_ReachesEmbeddingAndQuery()
    {
        // מכרטיס 2.1: ‏text בסכמה ובקלט, ומגיע מה-JSON עד ל-ProductQuery.QueryVector
        CatalogLookups lookups = LookupTestData.Create();
        var repository = new FakeCatalogRepository(lookups,
            new List<Shop.Domain.Entities.Product> { ProductTestData.CreateShirt(lookups) });
        var embedding = new FakeEmbeddingService();
        var tool = new SearchProductsTool(TestServices.CreateSearchService(repository, embedding: embedding));

        await tool.ExecuteAsync(Json("""{ "text": "לריצה" }"""), CancellationToken.None);

        Assert.Equal(new[] { "לריצה" }, embedding.QueryTexts);
        Assert.Same(FakeEmbeddingService.Vector, repository.LastQuery!.QueryVector);
    }

    [Fact]
    public async Task NoText_TextRankingIsNotInTheJson()
    {
        // JsonIgnore(WhenWritingNull): בלי text השדה לא נשלח למודל בכלל (D-115)
        var (tool, _) = Create();

        object result = await tool.ExecuteAsync(Json("{}"), CancellationToken.None);
        string json = JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.DoesNotContain("textRanking", json);
    }

    [Fact]
    public async Task WithText_TextRankingIsInTheJson()
    {
        var (tool, _) = Create();

        object result = await tool.ExecuteAsync(Json("""{ "text": "לריצה" }"""), CancellationToken.None);
        string json = JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"textRanking\":\"applied\"", json);
    }

    [Fact]
    public async Task JsonNull_ThrowsInvalidValue()
    {
        var (tool, _) = Create();

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => tool.ExecuteAsync(Json("null"), CancellationToken.None));

        Assert.Equal("INVALID_VALUE", ex.Error);
    }
}
