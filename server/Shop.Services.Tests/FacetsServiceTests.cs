// בדיקות ל-FacetsService: מידות לפי SortOrder, והשאר לפי שם (D-94).
using Shop.Services.Classes;
using Shop.Services.Tests.Fakes;

namespace Shop.Services.Tests;

public class FacetsServiceTests
{
    [Fact]
    public async Task GetAsync_SizesBySortOrder()
    {
        var service = new FacetsService(new FakeCatalogRepository(LookupTestData.Create()));

        var facets = await service.GetAsync(CancellationToken.None);

        // בנתונים הסדר הוא M, XS, S. לפי SortOrder: XS, S, M
        Assert.Equal(new[] { "XS", "S", "M" }, facets.Sizes);
    }

    [Fact]
    public async Task GetAsync_CategoriesAudiencesColorsByName()
    {
        var service = new FacetsService(new FakeCatalogRepository(LookupTestData.Create()));

        var facets = await service.GetAsync(CancellationToken.None);

        Assert.Equal(new[] { "גופיות", "חולצות" }, facets.Categories);
        Assert.Equal(new[] { "גברים", "נשים" }, facets.Audiences);
        Assert.Equal(new[] { "לבן", "שחור" }, facets.Colors);
    }
}
