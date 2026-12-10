// החיפוש של search_products: מתרגם שמות למזהים, מריץ שאילתה אחת,
// ואם אין התאמות, מחשב חלופות בקוד (D-08, D-11).
using Shop.Domain.Entities;
using Shop.Services.DTOs;
using Shop.Services.Interfaces;
using Shop.Services.Tools;

namespace Shop.Services.Classes;

public class ProductSearchService
{
    private readonly ICatalogRepository _repository;
    private readonly CatalogValueResolver _resolver;
    private readonly IPriceCalculator _priceCalculator;
    private readonly AlternativesFinder _alternativesFinder;

    public ProductSearchService(ICatalogRepository repository, CatalogValueResolver resolver,
                                IPriceCalculator priceCalculator, AlternativesFinder alternativesFinder)
    {
        _repository = repository;
        _resolver = resolver;
        _priceCalculator = priceCalculator;
        _alternativesFinder = alternativesFinder;
    }

    // limit is already validated by SearchProductsTool
    public async Task<SearchResultDto> SearchAsync(SearchProductsInput input, int limit, CancellationToken ct)
    {
        // 1. Names -> ids. An unknown name throws INVALID_VALUE with the allowed list (400)
        int? categoryId = null;
        if (input.Category != null)
        {
            categoryId = await _resolver.ResolveCategoryIdAsync(input.Category, ct);
        }

        int? audienceId = null;
        if (input.Audience != null)
        {
            audienceId = await _resolver.ResolveAudienceIdAsync(input.Audience, ct);
        }

        int? colorId = null;
        if (input.Color != null)
        {
            colorId = await _resolver.ResolveColorIdAsync(input.Color, ct);
        }

        // The whole Size is kept: alternatives need its SortOrder for "size +-step"
        Size? requestedSize = null;
        List<int>? sizeIds = null;
        if (input.Size != null)
        {
            requestedSize = await _resolver.ResolveSizeAsync(input.Size, ct);
            sizeIds = new List<int> { requestedSize.Id };
        }

        // 2. One query. Text ranking comes in card 2.1
        var query = new ProductQuery(
            CategoryId: categoryId,
            AudienceId: audienceId,
            SizeIds: sizeIds,
            ColorId: colorId,
            ExcludeColorId: null,
            MinPriceExclusive: null,
            MaxPrice: input.MaxPrice,
            QueryVector: null,
            Limit: limit);

        List<Product> products = await _repository.SearchAsync(query, ct);

        // 3. Matches, or alternatives - never both (D-11)
        var matches = new List<ProductMatchDto>();
        var alternatives = new List<AlternativeDto>();

        if (products.Count > 0)
        {
            foreach (var product in products)
            {
                matches.Add(ToMatch(product));
            }
        }
        else
        {
            // No match: alternatives computed in code. Settings are read only here (D-103)
            alternatives = await _alternativesFinder.FindAsync(query, requestedSize, input.Strict, ct);
        }

        // After the alternatives too: the time of the last stock check
        DateTime checkedAt = DateTime.UtcNow;
        return new SearchResultDto(matches, alternatives, checkedAt);
    }

    private ProductMatchDto ToMatch(Product product)
    {
        // Only combinations that are in stock (D-100)
        var inStock = product.Variants.Where(v => v.Stock > 0).ToList();

        // Sizes by SortOrder (36, 37... / XS, S, M), colors by name: same rule as facets (D-94)
        var sizes = inStock
            .Select(v => v.Size)
            .DistinctBy(s => s.Id)
            .OrderBy(s => s.SortOrder)
            .Select(s => s.Name)
            .ToList();

        var colors = inStock
            .Select(v => v.Color.Name)
            .Distinct()
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        return new ProductMatchDto(
            product.Id,
            product.Name,
            _priceCalculator.GetDisplayPrice(product),   // never product.Price directly (D-06)
            product.Category.Name,
            product.Audience.Name,
            sizes,
            colors);
    }
}