// בדיקות ל-GetProductDetailsTool: ‏MISSING_FIELD, ‏NOT_FOUND, כל הווריאנטים כולל מלאי 0 ובסדר הנכון,
// מחיר דרך IPriceCalculator ו-checkedAt (D-10, ‏D-96, ‏D-100).
using System.Text.Json;
using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Tests.Fakes;
using Shop.Services.Tools;

namespace Shop.Services.Tests;

public class GetProductDetailsToolTests
{
    private static GetProductDetailsTool Create()
    {
        CatalogLookups lookups = LookupTestData.Create();
        var products = new List<Shop.Domain.Entities.Product> { ProductTestData.CreateShirt(lookups) };
        var repository = new FakeCatalogRepository(lookups, products);
        return new GetProductDetailsTool(repository, new FakePriceCalculator());
    }

    private static JsonElement Json(string json)
    {
        return JsonDocument.Parse(json).RootElement;
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    public async Task MissingProductId_ThrowsMissingField(string json)
    {
        var tool = Create();

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => tool.ExecuteAsync(Json(json), CancellationToken.None));

        Assert.Equal("MISSING_FIELD", ex.Error);
        Assert.Equal("productId", ex.Field);
    }

    [Fact]
    public async Task UnknownProductId_ThrowsNotFound()
    {
        var tool = Create();

        var ex = await Assert.ThrowsAsync<ToolValidationException>(
            () => tool.ExecuteAsync(Json("""{ "productId": 999 }"""), CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Error);
        Assert.Equal("productId", ex.Field);
    }

    [Fact]
    public async Task ExistingProduct_ReturnsAllVariantsIncludingStockZero_Sorted()
    {
        var tool = Create();

        object result = await tool.ExecuteAsync(Json("""{ "productId": 10 }"""), CancellationToken.None);

        // לפי צבע (לבן לפני שחור), ובתוך כל צבע לפי SortOrder (XS, S, M). המלאי 0 נשאר (D-100)
        var details = Assert.IsType<ProductDetailsDto>(result);
        var expected = new List<VariantDto>
        {
            new("S", "לבן", 0),
            new("XS", "שחור", 1),
            new("S", "שחור", 0),
            new("M", "שחור", 3)
        };
        Assert.Equal(expected, details.Variants);
    }

    [Fact]
    public async Task ExistingProduct_DetailsPriceFromCalculatorAndCheckedAt()
    {
        var tool = Create();
        DateTime before = DateTime.UtcNow;

        object result = await tool.ExecuteAsync(Json("""{ "productId": 10 }"""), CancellationToken.None);

        DateTime after = DateTime.UtcNow;
        var details = Assert.IsType<ProductDetailsDto>(result);
        Assert.Equal(ProductTestData.ShirtId, details.ProductId);
        Assert.Equal("חולצה בסיסית", details.Name);
        Assert.Equal("חולצת כותנה", details.Description);
        Assert.Equal("חולצות", details.Category);
        Assert.Equal("נשים", details.Audience);
        Assert.Equal(80 + FakePriceCalculator.Markup, details.Price);
        Assert.InRange(details.CheckedAt, before, after);
        Assert.Equal(DateTimeKind.Utc, details.CheckedAt.Kind);
    }
}
