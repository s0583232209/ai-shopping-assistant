// בדיקות ל-CatalogValueResolver: שם קיים מחזיר מזהה, שם לא מוכר מחזיר allowed, ומטמון לבקשה אחת (SPEC §4.10).
using Shop.Services.Classes;
using Shop.Services.Exceptions;
using Shop.Services.Tests.Fakes;

namespace Shop.Services.Tests;

public class CatalogValueResolverTests
{
    private static CatalogValueResolver CreateResolver()
    {
        return new CatalogValueResolver(new FakeCatalogRepository(LookupTestData.Create()));
    }

    [Fact]
    public async Task KnownValues_ReturnTheirIds()
    {
        var resolver = CreateResolver();

        Assert.Equal(1, await resolver.ResolveCategoryIdAsync("חולצות", CancellationToken.None));
        Assert.Equal(2, await resolver.ResolveAudienceIdAsync("גברים", CancellationToken.None));
        Assert.Equal(2, await resolver.ResolveColorIdAsync("לבן", CancellationToken.None));
    }

    [Fact]
    public async Task KnownSize_ReturnsWholeSizeWithSortOrder()
    {
        var resolver = CreateResolver();

        var size = await resolver.ResolveSizeAsync("S", CancellationToken.None);

        Assert.Equal(3, size.Id);
        Assert.Equal(101, size.SortOrder);
    }

    [Fact]
    public async Task UnknownColor_ThrowsWithFieldAndAllowed()
    {
        var resolver = CreateResolver();

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => resolver.ResolveColorIdAsync("ורוד", CancellationToken.None));

        Assert.Equal("INVALID_VALUE", ex.Error);
        Assert.Equal("color", ex.Field);
        // הסדר כאן הוא סדר הטבלה: ה-resolver לא ממיין צבעים
        Assert.Equal(new[] { "שחור", "לבן" }, ex.Allowed!);
    }

    [Fact]
    public async Task NearMatch_IsNotAccepted()
    {
        // התאמה מדויקת בלבד: הקוד לא מנחש (D-01)
        var resolver = CreateResolver();

        await Assert.ThrowsAsync<ToolValidationException>(
            () => resolver.ResolveColorIdAsync("לבנה", CancellationToken.None));
    }

    [Fact]
    public async Task UnknownSize_AllowedSortedBySortOrder()
    {
        var resolver = CreateResolver();

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => resolver.ResolveSizeAsync("XXL", CancellationToken.None));

        Assert.Equal("size", ex.Field);
        Assert.Equal(new[] { "XS", "S", "M" }, ex.Allowed!);
    }

    [Fact]
    public async Task SeveralResolves_LoadLookupsOnlyOnce()
    {
        var repository = new FakeCatalogRepository(LookupTestData.Create());
        var resolver = new CatalogValueResolver(repository);

        await resolver.ResolveCategoryIdAsync("חולצות", CancellationToken.None);
        await resolver.ResolveColorIdAsync("לבן", CancellationToken.None);
        await resolver.ResolveSizeAsync("M", CancellationToken.None);

        Assert.Equal(1, repository.GetLookupsCallCount);
    }
}
