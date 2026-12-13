//ה-Tool של חיפוש מוצרים: הסכמה שהמודל רואה, ולידציה של strict, \u200Flimit ו-maxPrice, וקריאה ל-ProductSearchService (D-10, \u200FD-100)
using System.Text.Json;
using Shop.Services.Classes;
using Shop.Services.Exceptions;
using Shop.Services.Interfaces;

namespace Shop.Services.Tools;

public class SearchProductsTool : ITool
{
    private const int DefaultLimit = 5;
    private const int MaxLimit = 10;
    private static readonly string[] AllowedStrict = { "size", "price", "color" };
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ProductSearchService _searchService;

    public SearchProductsTool(ProductSearchService searchService)
    {
        _searchService = searchService;
    }

    public string Name => "search_products";

    public string Description =>
     "Search the store catalog. Use exact values from the valid-values list in the system prompt. " +
     "Only products with stock > 0 for the requested size/color are returned. " +
     "Use `text` for wishes that have no parameter; it orders results by relevance and never filters, " +
     "so still send every parameter you know. " +
     "If `textRanking` is `unavailable`, tell the customer the results are not ordered by their description. " +
     "Leave `strict` empty unless the customer explicitly insists on a constraint (\"not a shekel more\"). " +
     "If there are no matches, present the returned alternatives: do not search again with fewer constraints " +
     "or a shorter `strict`, unless the customer changes the request or a tool returned an error. " +
     "If there are no matches, `alternatives` explains what was relaxed.";

    public Type InputType => typeof(SearchProductsInput);

    // Handwritten JSON schema (D-12). Property names must match SearchProductsInput (camelCase)
    public object InputSchema => new
    {
        type = "object",
        properties = new
        {
            category = new { type = "string", description = "Exact category name from the valid-values list." },
            audience = new { type = "string", description = "Exact audience name from the valid-values list." },
            size = new { type = "string", description = "Exact size name from the valid-values list." },
            color = new { type = "string", description = "Exact color name from the valid-values list." },
            maxPrice = new { type = "number", exclusiveMinimum = 0, description = "Highest price the customer will pay." },
            text = new
            {
                type = "string",
                description = "Free description of what the customer wants that has no parameter, " +
                              "such as occasion, style or use (e.g. 'for a wedding'). " +
                              "Results are ordered by how well they match it. It never filters."
            },
            strict = new
            {
                type = "array",
                items = new { type = "string", @enum = AllowedStrict },
                description = "Only constraints the customer explicitly insisted on. Usually empty."},
                limit = new { type = "integer", minimum = 1, maximum = MaxLimit, description = "Max results. Default 5." }
        }
    };

    public async Task<object> ExecuteAsync(JsonElement input, CancellationToken ct)
    {
        // Wrong types (e.g. "limit": "abc") throw JsonException -> ToolRegistry returns 400
        SearchProductsInput? request = input.Deserialize<SearchProductsInput>(JsonOptions);
        if (request == null)
        {
            throw new ToolValidationException("INVALID_VALUE", "Input must be a JSON object");
        }

        // The model can fix all of these, so they are 400 and not 500 (D-13, D-100)
        if (request.Strict != null)
        {
            foreach (var value in request.Strict)
            {
                if (!AllowedStrict.Contains(value))
                {
                    throw new ToolValidationException("INVALID_STRICT", $"Unknown strict value '{value}'",
                        "strict", AllowedStrict);
                }
            }
        }

        int limit = request.Limit ?? DefaultLimit;
        if (limit < 1 || limit > MaxLimit)
        {
            throw new ToolValidationException("INVALID_VALUE", $"limit must be between 1 and {MaxLimit}", "limit");
        }

        if (request.MaxPrice != null && request.MaxPrice <= 0)
        {
            throw new ToolValidationException("INVALID_VALUE", "maxPrice must be greater than 0", "maxPrice");
        }

        return await _searchService.SearchAsync(request, limit, ct);
    }
}
