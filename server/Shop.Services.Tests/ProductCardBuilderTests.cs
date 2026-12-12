// בדיקות ל-ProductCardBuilder: סדר הכרטיסים לפי ה-ids, מחיר דרך IPriceCalculator, תמונה,
// ומידות וצבעים עם מלאי בלבד (D-05, D-06, D-15, D-76).
using Shop.Domain.Entities;
using Shop.Services.Classes;
using Shop.Services.DTOs;
using Shop.Services.Tests.Fakes;

namespace Shop.Services.Tests;

public class ProductCardBuilderTests
{
    private const int MissingId = 999;

    private static (ProductCardBuilder Builder, FakeCatalogRepository Repository) CreateBuilder()
    {
        CatalogLookups lookups = LookupTestData.Create();

        Product shirt = ProductTestData.CreateShirt(lookups);
        shirt.Images.Add(new ProductImage { ColorId = null, Url = "shirt.jpg" });

        // לגופייה אין תמונה: הכרטיס מקבל מחרוזת ריקה
        Product tankTop = ProductTestData.CreateTankTop(lookups);

        var repository = new FakeCatalogRepository(lookups, new List<Product> { shirt, tankTop });
        var builder = new ProductCardBuilder(repository, new FakePriceCalculator(), new ImageSelector());
        return (builder, repository);
    }

    [Fact]
    public async Task BuildAsync_CardsFollowTheOrderOfTheIds()
    {
        var (builder, _) = CreateBuilder();

        // ה-Fake מחזיר בסדר הפוך, כמו מסד שלא מבטיח סדר
        List<ProductCardDto> cards = await builder.BuildAsync(
            new List<int> { ProductTestData.TankTopId, ProductTestData.ShirtId }, CancellationToken.None);

        Assert.Equal(new[] { ProductTestData.TankTopId, ProductTestData.ShirtId },
                     cards.Select(c => c.ProductId));

        cards = await builder.BuildAsync(
            new List<int> { ProductTestData.ShirtId, ProductTestData.TankTopId }, CancellationToken.None);

        Assert.Equal(new[] { ProductTestData.ShirtId, ProductTestData.TankTopId },
                     cards.Select(c => c.ProductId));
    }

    [Fact]
    public async Task BuildAsync_IdNotInDatabase_GetsNoCard()
    {
        var (builder, _) = CreateBuilder();

        List<ProductCardDto> cards = await builder.BuildAsync(
            new List<int> { MissingId, ProductTestData.ShirtId }, CancellationToken.None);

        Assert.Single(cards);
        Assert.Equal(ProductTestData.ShirtId, cards[0].ProductId);
    }

    [Fact]
    public async Task BuildAsync_NoIds_DoesNotCallTheDatabase()
    {
        var (builder, repository) = CreateBuilder();

        List<ProductCardDto> cards = await builder.BuildAsync(new List<int>(), CancellationToken.None);

        Assert.Empty(cards);
        Assert.Equal(0, repository.GetByIdsCallCount);
    }

    [Fact]
    public async Task BuildAsync_PriceComesFromPriceCalculator()
    {
        var (builder, _) = CreateBuilder();

        List<ProductCardDto> cards = await builder.BuildAsync(
            new List<int> { ProductTestData.ShirtId }, CancellationToken.None);

        // מחיר החולצה במסד הוא 80. ‏80 + Markup מוכיח שהמחיר עבר דרך IPriceCalculator (D-06)
        Assert.Equal(80 + FakePriceCalculator.Markup, cards[0].Price);
    }

    [Fact]
    public async Task BuildAsync_ImageFromImageSelector_EmptyWhenNoImage()
    {
        var (builder, _) = CreateBuilder();

        List<ProductCardDto> cards = await builder.BuildAsync(
            new List<int> { ProductTestData.ShirtId, ProductTestData.TankTopId }, CancellationToken.None);

        Assert.Equal("shirt.jpg", cards[0].ImageUrl);
        Assert.Equal("", cards[1].ImageUrl);
    }

    [Fact]
    public async Task BuildAsync_OnlySizesAndColorsInStock_Sorted()
    {
        var (builder, _) = CreateBuilder();

        List<ProductCardDto> cards = await builder.BuildAsync(
            new List<int> { ProductTestData.ShirtId }, CancellationToken.None);

        // חולצה: S אזל בשני הצבעים, ולבן אזל. במלאי: XS ו-M, רק בשחור. מידות לפי SortOrder
        Assert.Equal(new[] { "XS", "M" }, cards[0].AvailableSizes);
        Assert.Equal(new[] { "שחור" }, cards[0].AvailableColors);
    }

    [Fact]
    public async Task BuildAsync_SizeInTwoColors_AppearsOnce()
    {
        var (builder, _) = CreateBuilder();

        List<ProductCardDto> cards = await builder.BuildAsync(
            new List<int> { ProductTestData.TankTopId }, CancellationToken.None);

        // גופייה: M קיים בשחור ובלבן. צבעים לפי שם (Ordinal): "לבן" לפני "שחור"
        Assert.Equal(new[] { "XS", "M" }, cards[0].AvailableSizes);
        Assert.Equal(new[] { "לבן", "שחור" }, cards[0].AvailableColors);
    }

    [Fact]
    public async Task BuildCatalogAsync_ReturnsAllProducts()
    {
        var (builder, _) = CreateBuilder();

        List<ProductCardDto> cards = await builder.BuildCatalogAsync(CancellationToken.None);

        Assert.Equal(new[] { ProductTestData.ShirtId, ProductTestData.TankTopId },
                     cards.Select(c => c.ProductId));
        Assert.Equal(80 + FakePriceCalculator.Markup, cards[0].Price);
    }
}
