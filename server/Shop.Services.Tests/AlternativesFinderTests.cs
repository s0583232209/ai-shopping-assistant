// בדיקות ל-AlternativesFinder (D-11, D-101, D-102, D-103):
// ה-ProductQuery שנבנה לכל סוג, שכל חלופה מרפה תנאי אחד, שקטגוריה וקהל לא מורפים, כיבוד strict,
// PerType, OverBy, ו-Sizes/Colors רק מווריאנטים שבמלאי, עם התנאים האחרים על אותו וריאנט.
// ה-Repository מזויף: כאן בודקים מה נשלח אליו ומה נבנה מהתוצאה. השאילתה עצמה נבדקת ב-Shop.Infrastructure.Tests.
using System.Text.Json;
using Shop.Domain.Entities;
using Shop.Services.DTOs;
using Shop.Services.Tests.Fakes;

namespace Shop.Services.Tests;

public class AlternativesFinderTests
{
    // Ids from LookupTestData: category 1 = חולצות, audience 1 = נשים,
    // colors 1 = שחור, 2 = לבן. Sizes: XS (2, SortOrder 100), S (3, 101), M (1, 102)
    private const int CategoryId = 1;
    private const int AudienceId = 1;
    private const int Black = 1;
    private const int White = 2;
    private const int SizeM = 1;
    private const int SizeXS = 2;
    private const int SizeS = 3;

    private readonly CatalogLookups _lookups = LookupTestData.Create();

    // The original query that found nothing: white, size S, up to 100
    private static ProductQuery OriginalQuery(int? colorId = White, decimal? maxPrice = 100, bool withSize = true)
    {
        return new ProductQuery(
            CategoryId: CategoryId,
            AudienceId: AudienceId,
            SizeIds: withSize ? new List<int> { SizeS } : null,
            ColorId: colorId,
            ExcludeColorId: null,
            MinPriceExclusive: null,
            MaxPrice: maxPrice,
            QueryVector: null,
            Limit: 5);
    }

    private Size RequestedS => _lookups.Sizes.Single(s => s.Id == SizeS);

    private Product CreateProduct(int id, decimal price, params (string Size, string Color, int Stock)[] variants)
    {
        var product = new Product
        {
            Id = id,
            Name = $"מוצר {id}",
            Price = price,
            CategoryId = CategoryId,
            AudienceId = AudienceId,
            Category = _lookups.Categories.Single(c => c.Id == CategoryId),
            Audience = _lookups.Audiences.Single(a => a.Id == AudienceId)
        };
        foreach (var (size, color, stock) in variants)
        {
            var sizeEntity = _lookups.Sizes.Single(s => s.Name == size);
            var colorEntity = _lookups.Colors.Single(c => c.Name == color);
            product.Variants.Add(new ProductVariant
            {
                Size = sizeEntity, SizeId = sizeEntity.Id,
                Color = colorEntity, ColorId = colorEntity.Id,
                Stock = stock
            });
        }
        return product;
    }

    // A repository that returns the same product for every alternative query
    private FakeCatalogRepository RepositoryReturning(params Product[] products)
    {
        var repository = new FakeCatalogRepository(_lookups);
        repository.OnSearch = q => products.ToList();
        return repository;
    }

    // ---------- every reason, and the query built for it ----------

    [Fact]
    public async Task AllConstraintsGiven_OneQueryPerReason_InFixedOrder()
    {
        var repository = RepositoryReturning(CreateProduct(7, 110, ("M", "לבן", 1), ("S", "שחור", 1)));
        var finder = TestServices.CreateAlternativesFinder(repository);

        var result = await finder.FindAsync(OriginalQuery(), RequestedS, null, CancellationToken.None);

        Assert.Equal(new[] { "SIZE_NEARBY", "PRICE_ABOVE_MAX", "OTHER_COLOR" }, result.Select(a => a.Reason));
        Assert.Equal(3, repository.Queries.Count);
    }

    [Fact]
    public async Task SizeNearby_QueryHasNearbySizes_AndNothingElseChanges()
    {
        var repository = RepositoryReturning();
        var finder = TestServices.CreateAlternativesFinder(repository);

        await finder.FindAsync(OriginalQuery(), RequestedS, null, CancellationToken.None);

        // S (101) with step 1: XS (100) and M (102), without S itself
        ProductQuery query = repository.Queries[0];
        Assert.Equal(new[] { SizeM, SizeXS }.Order(), query.SizeIds!.Order());   // order does not matter
        Assert.DoesNotContain(SizeS, query.SizeIds!);
        Assert.Equal(White, query.ColorId);
        Assert.Equal(100, query.MaxPrice);
        Assert.Null(query.ExcludeColorId);
        Assert.Null(query.MinPriceExclusive);
    }

    [Fact]
    public async Task PriceAboveMax_QueryIsAboveMaxUpToTolerance_AndNothingElseChanges()
    {
        var repository = RepositoryReturning();
        var finder = TestServices.CreateAlternativesFinder(repository);

        await finder.FindAsync(OriginalQuery(), RequestedS, null, CancellationToken.None);

        // 100 with 15%: above 100, up to 115
        ProductQuery query = repository.Queries[1];
        Assert.Equal(100, query.MinPriceExclusive);
        Assert.Equal(115, query.MaxPrice);
        Assert.Equal(new[] { SizeS }, query.SizeIds!);
        Assert.Equal(White, query.ColorId);
        Assert.Null(query.ExcludeColorId);
    }

    [Fact]
    public async Task OtherColor_QueryExcludesRequestedColor_AndNothingElseChanges()
    {
        var repository = RepositoryReturning();
        var finder = TestServices.CreateAlternativesFinder(repository);

        await finder.FindAsync(OriginalQuery(), RequestedS, null, CancellationToken.None);

        ProductQuery query = repository.Queries[2];
        Assert.Null(query.ColorId);
        Assert.Equal(White, query.ExcludeColorId);
        Assert.Equal(new[] { SizeS }, query.SizeIds!);
        Assert.Equal(100, query.MaxPrice);
        Assert.Null(query.MinPriceExclusive);
    }

    // פריט 3 בצ'קליסט: אף חלופה לא משנה קטגוריה או קהל
    [Fact]
    public async Task CategoryAndAudience_AreNeverRelaxed()
    {
        var repository = RepositoryReturning();
        var finder = TestServices.CreateAlternativesFinder(repository);

        await finder.FindAsync(OriginalQuery(), RequestedS, null, CancellationToken.None);

        Assert.Equal(3, repository.Queries.Count);
        Assert.All(repository.Queries, q =>
        {
            Assert.Equal(CategoryId, q.CategoryId);
            Assert.Equal(AudienceId, q.AudienceId);
        });
    }

    [Fact]
    public async Task ToleranceComesFromSettings()
    {
        var repository = RepositoryReturning();
        var settings = FakeSettingsRepository.WithDefaults();
        settings.Set("AlternativePriceTolerancePercent", "20");
        var finder = TestServices.CreateAlternativesFinder(repository, settings);

        await finder.FindAsync(OriginalQuery(), RequestedS, null, CancellationToken.None);

        Assert.Equal(120, repository.Queries[1].MaxPrice);
    }

    [Fact]
    public async Task SizeStepComesFromSettings()
    {
        // XS (100) with step 2: S (101) and M (102)
        var repository = RepositoryReturning();
        var settings = FakeSettingsRepository.WithDefaults();
        settings.Set("AlternativeSizeStep", "2");
        var finder = TestServices.CreateAlternativesFinder(repository, settings);
        Size requestedXS = _lookups.Sizes.Single(s => s.Id == SizeXS);
        ProductQuery original = OriginalQuery() with { SizeIds = new List<int> { SizeXS } };

        await finder.FindAsync(original, requestedXS, null, CancellationToken.None);

        Assert.Equal(new[] { SizeS, SizeM }.Order(), repository.Queries[0].SizeIds!.Order());
    }

    [Fact]
    public async Task SizeWithoutNeighbors_NoSizeQuery()
    {
        // A size alone in its group (like 45 before XS): nothing within +-1
        var lookups = new CatalogLookups(_lookups.Categories, _lookups.Audiences, _lookups.Colors,
            new List<Size> { new() { Id = 50, Name = "45", SortOrder = 18 }, new() { Id = 51, Name = "XS", SortOrder = 101 } });
        var repository = new FakeCatalogRepository(lookups);
        repository.OnSearch = q => new List<Product>();
        var finder = TestServices.CreateAlternativesFinder(repository);
        ProductQuery original = OriginalQuery(colorId: null, maxPrice: null) with { SizeIds = new List<int> { 50 } };

        var result = await finder.FindAsync(original, lookups.Sizes[0], null, CancellationToken.None);

        Assert.Empty(result);
        Assert.Empty(repository.Queries);
    }

    // ---------- strict and missing constraints ----------

    // פריט 2 בצ'קליסט, ואותו דבר למידה ולצבע
    [Theory]
    [InlineData("size", "SIZE_NEARBY")]
    [InlineData("price", "PRICE_ABOVE_MAX")]
    [InlineData("color", "OTHER_COLOR")]
    public async Task StrictValue_SkipsOnlyItsReason(string strictValue, string skippedReason)
    {
        var repository = RepositoryReturning(CreateProduct(7, 110, ("M", "לבן", 1), ("S", "שחור", 1)));
        var finder = TestServices.CreateAlternativesFinder(repository);

        var result = await finder.FindAsync(OriginalQuery(), RequestedS, new[] { strictValue }, CancellationToken.None);

        Assert.DoesNotContain(result, a => a.Reason == skippedReason);
        Assert.Equal(2, result.Count);
        Assert.Equal(2, repository.Queries.Count);
    }

    [Fact]
    public async Task StrictPrice_NoQueryAboveMaxPrice()
    {
        var repository = RepositoryReturning();
        var finder = TestServices.CreateAlternativesFinder(repository);

        await finder.FindAsync(OriginalQuery(), RequestedS, new[] { "price" }, CancellationToken.None);

        Assert.All(repository.Queries, q =>
        {
            Assert.Equal(100, q.MaxPrice);
            Assert.Null(q.MinPriceExclusive);
        });
    }

    [Fact]
    public async Task AllStrict_NoAlternatives_AndNoQueries()
    {
        var repository = RepositoryReturning(CreateProduct(7, 110, ("M", "לבן", 1)));
        var finder = TestServices.CreateAlternativesFinder(repository);

        var result = await finder.FindAsync(OriginalQuery(), RequestedS,
                                            new[] { "size", "price", "color" }, CancellationToken.None);

        Assert.Empty(result);
        Assert.Empty(repository.Queries);
    }

    [Fact]
    public async Task NoSizeColorOrPrice_NothingToRelax()
    {
        var repository = RepositoryReturning(CreateProduct(7, 110, ("M", "לבן", 1)));
        var finder = TestServices.CreateAlternativesFinder(repository);
        ProductQuery original = OriginalQuery(colorId: null, maxPrice: null, withSize: false);

        var result = await finder.FindAsync(original, null, null, CancellationToken.None);

        Assert.Empty(result);
        Assert.Empty(repository.Queries);
    }

    // ---------- PerType ----------

    [Fact]
    public async Task PerType_IsTheLimitOfEveryQuery()
    {
        var repository = RepositoryReturning();
        var settings = FakeSettingsRepository.WithDefaults();
        settings.Set("AlternativesPerType", "2");
        var finder = TestServices.CreateAlternativesFinder(repository, settings);

        await finder.FindAsync(OriginalQuery(), RequestedS, null, CancellationToken.None);

        Assert.All(repository.Queries, q => Assert.Equal(2, q.Limit));
    }

    [Fact]
    public async Task EveryReturnedProduct_BecomesAnAlternative()
    {
        // The repository already applies Limit = PerType, so each product it returns is used
        var repository = RepositoryReturning(
            CreateProduct(7, 105, ("M", "לבן", 1), ("S", "שחור", 1)),
            CreateProduct(8, 110, ("XS", "לבן", 1), ("S", "שחור", 1)));
        var settings = FakeSettingsRepository.WithDefaults();
        settings.Set("AlternativesPerType", "2");
        var finder = TestServices.CreateAlternativesFinder(repository, settings);

        var result = await finder.FindAsync(OriginalQuery(), RequestedS, null, CancellationToken.None);

        Assert.Equal(2, result.Count(a => a.Reason == "SIZE_NEARBY"));
        Assert.Equal(2, result.Count(a => a.Reason == "PRICE_ABOVE_MAX"));
        Assert.Equal(2, result.Count(a => a.Reason == "OTHER_COLOR"));
    }

    // ---------- the result of each reason ----------

    [Fact]
    public async Task PriceAboveMax_PriceAndOverByComeFromPriceCalculator()
    {
        var repository = RepositoryReturning(CreateProduct(7, 110, ("S", "לבן", 1)));
        var finder = TestServices.CreateAlternativesFinder(repository);

        var result = await finder.FindAsync(OriginalQuery(), null, new[] { "color" }, CancellationToken.None);

        // Display price = 110 + Markup (D-06). overBy = display price - maxPrice
        AlternativeDto alternative = result.Single();
        Assert.Equal("PRICE_ABOVE_MAX", alternative.Reason);
        Assert.Equal(110 + FakePriceCalculator.Markup, alternative.Price);
        Assert.Equal(110 + FakePriceCalculator.Markup - 100, alternative.OverBy);
        Assert.Null(alternative.Sizes);
        Assert.Null(alternative.Colors);
    }

    [Fact]
    public async Task SizeNearby_SizesAreNearbyInStockInRequestedColor_BySortOrder()
    {
        // M white and XS white in stock -> both, XS first (SortOrder).
        // XS black is in stock but black was not asked; M white 0 is not counted twice; S is the requested size
        var product = CreateProduct(7, 90,
            ("M", "לבן", 2), ("XS", "שחור", 5), ("XS", "לבן", 1), ("S", "לבן", 0), ("M", "שחור", 3));
        var repository = RepositoryReturning(product);
        var finder = TestServices.CreateAlternativesFinder(repository);

        var result = await finder.FindAsync(OriginalQuery(), RequestedS, new[] { "price", "color" },
                                            CancellationToken.None);

        AlternativeDto alternative = result.Single();
        Assert.Equal("SIZE_NEARBY", alternative.Reason);
        Assert.Equal(new[] { "XS", "M" }, alternative.Sizes!);
        Assert.Equal(90 + FakePriceCalculator.Markup, alternative.Price);
        Assert.Null(alternative.Colors);
        Assert.Null(alternative.OverBy);
    }

    [Fact]
    public async Task SizeNearby_SizeOutOfStockInRequestedColor_IsNotShown()
    {
        // M exists in white but sold out, and in stock only in black: M is not a "white nearby size"
        var product = CreateProduct(7, 90, ("XS", "לבן", 1), ("M", "לבן", 0), ("M", "שחור", 4));
        var repository = RepositoryReturning(product);
        var finder = TestServices.CreateAlternativesFinder(repository);

        var result = await finder.FindAsync(OriginalQuery(), RequestedS, new[] { "price", "color" },
                                            CancellationToken.None);

        Assert.Equal(new[] { "XS" }, result.Single().Sizes!);
    }

    [Fact]
    public async Task OtherColor_ColorsAreOtherColorsInStockInRequestedSize()
    {
        // S black in stock -> black. M black does not count (not the requested size), white is the requested color
        var product = CreateProduct(7, 90, ("S", "שחור", 2), ("S", "לבן", 0), ("M", "שחור", 3));
        var repository = RepositoryReturning(product);
        var finder = TestServices.CreateAlternativesFinder(repository);

        var result = await finder.FindAsync(OriginalQuery(), RequestedS, new[] { "size", "price" },
                                            CancellationToken.None);

        AlternativeDto alternative = result.Single();
        Assert.Equal("OTHER_COLOR", alternative.Reason);
        Assert.Equal(new[] { "שחור" }, alternative.Colors!);
        Assert.Null(alternative.Sizes);
        Assert.Null(alternative.OverBy);
    }

    [Fact]
    public async Task OtherColor_WithoutRequestedSize_AllOtherColorsInStock_ByName()
    {
        // No size asked, and black is requested: white from any size. Sorted by name (Ordinal)
        var product = CreateProduct(7, 90, ("M", "לבן", 1), ("XS", "לבן", 2), ("S", "שחור", 3));
        var repository = RepositoryReturning(product);
        var finder = TestServices.CreateAlternativesFinder(repository);
        ProductQuery original = OriginalQuery(colorId: Black, maxPrice: null, withSize: false);

        var result = await finder.FindAsync(original, null, null, CancellationToken.None);

        Assert.Equal(new[] { "לבן" }, result.Single().Colors!);
    }

    [Fact]
    public async Task NothingFound_NoAlternatives()
    {
        var repository = RepositoryReturning();
        var finder = TestServices.CreateAlternativesFinder(repository);

        var result = await finder.FindAsync(OriginalQuery(), RequestedS, null, CancellationToken.None);

        Assert.Empty(result);
        Assert.Equal(3, repository.Queries.Count);
    }

    // ---------- settings are read on every call (D-103) ----------

    [Fact]
    public async Task SettingsChange_AppliesOnNextCall()
    {
        var repository = RepositoryReturning();
        var settings = FakeSettingsRepository.WithDefaults();
        var finder = TestServices.CreateAlternativesFinder(repository, settings);

        await finder.FindAsync(OriginalQuery(), null, new[] { "color" }, CancellationToken.None);
        settings.Set("AlternativePriceTolerancePercent", "30");
        await finder.FindAsync(OriginalQuery(), null, new[] { "color" }, CancellationToken.None);

        Assert.Equal(115, repository.Queries[0].MaxPrice);
        Assert.Equal(130, repository.Queries[1].MaxPrice);
    }

    // ---------- JSON: each alternative shows only its own field ----------

    [Fact]
    public void Json_NullFieldsAreNotWritten()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var priceAlternative = new AlternativeDto(17, "Street Pro", 329, "PRICE_ABOVE_MAX", null, null, 29);
        var sizeAlternative = new AlternativeDto(12, "Cloud Runner", 279, "SIZE_NEARBY",
                                                 new List<string> { "37", "39" }, null, null);

        string priceJson = JsonSerializer.Serialize(priceAlternative, options);
        string sizeJson = JsonSerializer.Serialize(sizeAlternative, options);

        Assert.Contains("\"overBy\":29", priceJson);
        Assert.DoesNotContain("sizes", priceJson);
        Assert.DoesNotContain("colors", priceJson);

        Assert.Contains("\"sizes\":[\"37\",\"39\"]", sizeJson);
        Assert.DoesNotContain("overBy", sizeJson);
        Assert.DoesNotContain("colors", sizeJson);
    }
}
