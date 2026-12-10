// בדיקות ל-ProductSearchService: מיפוי השמות למזהים ב-ProductQuery, ומיפוי התוצאה (מחיר, מידות, צבעים, checkedAt).
// ה-Repository מזויף ולא מסנן, ולכן כאן לא בודקים איזה מוצר חוזר. את זה בודקות בדיקות האינטגרציה.
using Shop.Services.Classes;
using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Tests.Fakes;
using Shop.Services.Tools;

namespace Shop.Services.Tests;

public class ProductSearchServiceTests
{
    private static (ProductSearchService Service, FakeCatalogRepository Repository) Create()
    {
        CatalogLookups lookups = LookupTestData.Create();
        var products = new List<Shop.Domain.Entities.Product>
        {
            ProductTestData.CreateShirt(lookups),
            ProductTestData.CreateTankTop(lookups)
        };
        var repository = new FakeCatalogRepository(lookups, products);
        var service = TestServices.CreateSearchService(repository);
        return (service, repository);
    }

    private static SearchProductsInput Input(string? category = null, string? audience = null,
        string? size = null, string? color = null, decimal? maxPrice = null)
    {
        return new SearchProductsInput(category, audience, size, color, maxPrice, null, null);
    }

    [Fact]
    public async Task AllNames_AreMappedToIdsInTheQuery()
    {
        var (service, repository) = Create();

        await service.SearchAsync(Input("גופיות", "נשים", "S", "לבן", 300), 7, CancellationToken.None);

        ProductQuery query = repository.LastQuery!;
        Assert.Equal(2, query.CategoryId);
        Assert.Equal(1, query.AudienceId);
        Assert.Equal(new[] { 3 }, query.SizeIds!);
        Assert.Equal(2, query.ColorId);
        Assert.Equal(300, query.MaxPrice);
        Assert.Equal(7, query.Limit);
    }

    [Fact]
    public async Task MainQuery_HasNoAlternativeOrRankingFields()
    {
        // השדות של החלופות נקבעים רק ב-AlternativesFinder, והדירוג לפי text מגיע ב-2.1
        var (service, repository) = Create();

        await service.SearchAsync(Input("גופיות", "נשים", "S", "לבן", 300), 5, CancellationToken.None);

        ProductQuery query = repository.LastQuery!;
        Assert.Null(query.ExcludeColorId);
        Assert.Null(query.MinPriceExclusive);
        Assert.Null(query.QueryVector);
    }

    [Fact]
    public async Task NoFilters_QueryHasOnlyLimit()
    {
        var (service, repository) = Create();

        await service.SearchAsync(Input(), 5, CancellationToken.None);

        ProductQuery query = repository.LastQuery!;
        Assert.Null(query.CategoryId);
        Assert.Null(query.AudienceId);
        Assert.Null(query.SizeIds);
        Assert.Null(query.ColorId);
        Assert.Null(query.MaxPrice);
        Assert.Equal(5, query.Limit);
    }

    [Fact]
    public async Task UnknownColor_ThrowsWithAllowedColors_AndDoesNotSearch()
    {
        var (service, repository) = Create();

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => service.SearchAsync(Input(color: "ורוד"), 5, CancellationToken.None));

        Assert.Equal("INVALID_VALUE", ex.Error);
        Assert.Equal("color", ex.Field);
        Assert.Equal(new[] { "שחור", "לבן" }, ex.Allowed!);
        Assert.Null(repository.LastQuery);
    }

    [Fact]
    public async Task Price_ComesFromPriceCalculator()
    {
        var (service, _) = Create();

        SearchResultDto result = await service.SearchAsync(Input(), 5, CancellationToken.None);

        // 80 במסד, ו-1080 בפלט: המחיר עבר דרך IPriceCalculator (D-06)
        Assert.Equal(80 + FakePriceCalculator.Markup, result.Matches[0].Price);
        Assert.Equal(50 + FakePriceCalculator.Markup, result.Matches[1].Price);
    }

    [Fact]
    public async Task AvailableSizesAndColors_OnlyInStock()
    {
        var (service, _) = Create();

        SearchResultDto result = await service.SearchAsync(Input(), 5, CancellationToken.None);

        // בחולצה, S אזל בשני הצבעים, והלבן קיים רק ב-S. לכן אין S ואין לבן
        ProductMatchDto shirt = result.Matches[0];
        Assert.Equal(new[] { "XS", "M" }, shirt.AvailableSizes);
        Assert.Equal(new[] { "שחור" }, shirt.AvailableColors);
    }

    [Fact]
    public async Task AvailableSizesAndColors_SortedAndWithoutDuplicates()
    {
        var (service, _) = Create();

        SearchResultDto result = await service.SearchAsync(Input(), 5, CancellationToken.None);

        // בגופייה M קיים בשני צבעים, ומופיע פעם אחת. מידות לפי SortOrder, וצבעים לפי שם (D-100)
        ProductMatchDto tankTop = result.Matches[1];
        Assert.Equal(new[] { "XS", "M" }, tankTop.AvailableSizes);
        Assert.Equal(new[] { "לבן", "שחור" }, tankTop.AvailableColors);
    }

    [Fact]
    public async Task Result_HasNamesCheckedAtAndEmptyAlternatives()
    {
        var (service, _) = Create();
        DateTime before = DateTime.UtcNow;

        SearchResultDto result = await service.SearchAsync(Input(), 5, CancellationToken.None);

        DateTime after = DateTime.UtcNow;
        ProductMatchDto shirt = result.Matches[0];
        Assert.Equal(ProductTestData.ShirtId, shirt.ProductId);
        Assert.Equal("חולצה בסיסית", shirt.Name);
        Assert.Equal("חולצות", shirt.Category);
        Assert.Equal("נשים", shirt.Audience);
        Assert.Empty(result.Alternatives);
        Assert.InRange(result.CheckedAt, before, after);
        Assert.Equal(DateTimeKind.Utc, result.CheckedAt.Kind);
    }

    // פריט 5 בצ'קליסט: כשיש התאמות, לא חוזרות חלופות. וגם ההגדרות לא נקראות בכלל (D-103)
    [Fact]
    public async Task WithMatches_NoAlternatives_AndSettingsAreNotRead()
    {
        CatalogLookups lookups = LookupTestData.Create();
        var repository = new FakeCatalogRepository(lookups,
            new List<Shop.Domain.Entities.Product> { ProductTestData.CreateShirt(lookups) });
        var settings = FakeSettingsRepository.WithDefaults();
        var service = TestServices.CreateSearchService(repository, settings);

        SearchResultDto result = await service.SearchAsync(Input("חולצות", "נשים", "M", "שחור", 300),
                                                           5, CancellationToken.None);

        Assert.Single(result.Matches);
        Assert.Empty(result.Alternatives);
        Assert.Single(repository.Queries);          // only the main query
        Assert.Equal(0, settings.GetAllCallCount);
    }

    [Fact]
    public async Task NoMatches_ReturnsAlternatives_AndNoMatches()
    {
        CatalogLookups lookups = LookupTestData.Create();
        var shirt = ProductTestData.CreateShirt(lookups);
        var repository = new FakeCatalogRepository(lookups);
        // The first query (the main one) finds nothing. Every alternative query finds the shirt
        repository.OnSearch = q => repository.Queries.Count == 1
            ? new List<Shop.Domain.Entities.Product>()
            : new List<Shop.Domain.Entities.Product> { shirt };
        var service = TestServices.CreateSearchService(repository);

        SearchResultDto result = await service.SearchAsync(Input("חולצות", "נשים", "S", "לבן", 50),
                                                           5, CancellationToken.None);

        Assert.Empty(result.Matches);
        Assert.Equal(new[] { "SIZE_NEARBY", "PRICE_ABOVE_MAX", "OTHER_COLOR" },
                     result.Alternatives.Select(a => a.Reason));
        Assert.Equal(4, repository.Queries.Count);  // main + one per reason
    }

    [Fact]
    public async Task NoMatches_StrictIsPassedToAlternatives()
    {
        CatalogLookups lookups = LookupTestData.Create();
        var shirt = ProductTestData.CreateShirt(lookups);
        var repository = new FakeCatalogRepository(lookups);
        repository.OnSearch = q => repository.Queries.Count == 1
            ? new List<Shop.Domain.Entities.Product>()
            : new List<Shop.Domain.Entities.Product> { shirt };
        var service = TestServices.CreateSearchService(repository);
        var input = new SearchProductsInput("חולצות", "נשים", "S", "לבן", 50, new[] { "price" }, null);

        SearchResultDto result = await service.SearchAsync(input, 5, CancellationToken.None);

        Assert.DoesNotContain(result.Alternatives, a => a.Reason == "PRICE_ABOVE_MAX");
    }
}
