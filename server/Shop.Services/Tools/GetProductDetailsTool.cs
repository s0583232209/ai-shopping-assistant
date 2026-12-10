// ה - Tool של פרטי מוצר: כל הווריאנטים כולל מלאי 0, ומחיר דרך IPriceCalculator (D-10). חסר: MISSING_FIELD.לא קיים: NOT_FOUND
using System.Text.Json;
using Shop.Domain.Entities;
using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Interfaces;

namespace Shop.Services.Tools;

public class GetProductDetailsTool : ITool
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ICatalogRepository _repository;
    private readonly IPriceCalculator _priceCalculator;

    public GetProductDetailsTool(ICatalogRepository repository, IPriceCalculator priceCalculator)
    {
        _repository = repository;
        _priceCalculator = priceCalculator;
    }

    public string Name => "get_product_details";

    public string Description =>
        "Get one product by productId (from search results): description, price, and stock for every " +
        "size and color combination. Stock 0 means sold out.";

    public Type InputType => typeof(GetProductDetailsInput);

    public object InputSchema => new
    {
        type = "object",
        properties = new
        {
            productId = new { type = "integer", description = "productId from search_products results." }
        },
        required = new[] { "productId" }
    };

    public async Task<object> ExecuteAsync(JsonElement input, CancellationToken ct)
    {
        GetProductDetailsInput? request = input.Deserialize<GetProductDetailsInput>(JsonOptions);
        if (request?.ProductId == null)
        {
            throw new ToolValidationException("MISSING_FIELD", "productId is required", "productId");
        }

        int productId = request.ProductId.Value;
        Product? product = await _repository.GetDetailsAsync(productId, ct);
        DateTime checkedAt = DateTime.UtcNow;

        if (product == null)
        {
            throw new ToolValidationException("NOT_FOUND", $"No product with productId {productId}", "productId");
        }

        // All variants, stock 0 included, so the model can say "sold out".
        // By color, then by size SortOrder (D-100)
        var variants = product.Variants
            .OrderBy(v => v.Color.Name, StringComparer.Ordinal)
            .ThenBy(v => v.Size.SortOrder)
            .Select(v => new VariantDto(v.Size.Name, v.Color.Name, v.Stock))
            .ToList();

        return new ProductDetailsDto(
            product.Id,
            product.Name,
            _priceCalculator.GetDisplayPrice(product),   // never product.Price directly (D-06)
            product.Description,
            product.Category.Name,
            product.Audience.Name,
            variants,
            checkedAt);
    }
}