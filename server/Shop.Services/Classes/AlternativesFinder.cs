// כשאין התאמה, מחשב חלופות: כל חלופה מרפה תנאי אחד בלבד (D-11).
// לא ניגש למסד בעצמו: רק בונה ProductQuery חדש לכל סוג, וה-Repository מריץ (D-74).
// כל חלופה מציגה את כל המידות הסמוכות או את כל הצבעים האחרים שבמלאי (D-102).
using Microsoft.Extensions.Logging;
using Shop.Domain.Entities;
using Shop.Services.DTOs;
using Shop.Services.Interfaces;

namespace Shop.Services.Classes;

public class AlternativesFinder
{
    // Reason codes (D-101). The model turns them into a Hebrew explanation
    private const string SizeNearby = "SIZE_NEARBY";
    private const string PriceAboveMax = "PRICE_ABOVE_MAX";
    private const string OtherColor = "OTHER_COLOR";

    private readonly ICatalogRepository _repository;
    private readonly SettingsService _settingsService;
    private readonly CatalogValueResolver _resolver;
    private readonly IPriceCalculator _priceCalculator;
    private readonly ILogger<AlternativesFinder> _logger;

    public AlternativesFinder(ICatalogRepository repository, SettingsService settingsService,
                              CatalogValueResolver resolver, IPriceCalculator priceCalculator,
                              ILogger<AlternativesFinder> logger)
    {
        _repository = repository;
        _settingsService = settingsService;
        _resolver = resolver;
        _priceCalculator = priceCalculator;
        _logger = logger;
    }

    // Called only when the original query returned no products.
    // Category and audience are never touched: every query below is a copy of the original (D-11)
    public async Task<List<AlternativeDto>> FindAsync(
        ProductQuery query, Size? requestedSize, string[]? strict, CancellationToken ct)
    {
        AlternativeSettings settings = await _settingsService.GetAlternativeSettingsAsync(ct);
        string[] strictValues = strict ?? Array.Empty<string>();
        var alternatives = new List<AlternativeDto>();

        // Each type runs only if the customer gave that constraint and did not insist on it
        if (requestedSize != null && !strictValues.Contains("size"))
        {
            await AddSizeNearbyAsync(query, requestedSize, settings, alternatives, ct);
        }
        else if (requestedSize != null)
        {
            _logger.LogInformation("Alternative {Reason} skipped: in strict", SizeNearby);
        }

        if (query.MaxPrice != null && !strictValues.Contains("price"))
        {
            await AddPriceAboveMaxAsync(query, settings, alternatives, ct);
        }
        else if (query.MaxPrice != null)
        {
            _logger.LogInformation("Alternative {Reason} skipped: in strict", PriceAboveMax);
        }

        if (query.ColorId != null && !strictValues.Contains("color"))
        {
            await AddOtherColorAsync(query, settings, alternatives, ct);
        }
        else if (query.ColorId != null)
        {
            _logger.LogInformation("Alternative {Reason} skipped: in strict", OtherColor);
        }

        return alternatives;
    }

    // Sizes within +-SizeStep by SortOrder, without the requested size. Color and price stay as asked
    private async Task AddSizeNearbyAsync(ProductQuery query, Size requestedSize, AlternativeSettings settings,
                                          List<AlternativeDto> alternatives, CancellationToken ct)
    {
        List<Size> allSizes = await _resolver.GetSizesAsync(ct);
        List<int> nearbyIds = allSizes
            .Where(s => s.Id != requestedSize.Id
                     && Math.Abs(s.SortOrder - requestedSize.SortOrder) <= settings.SizeStep)
            .Select(s => s.Id)
            .ToList();

        // e.g. the last size in its group with SizeStep = 0 neighbors: nothing to search
        if (nearbyIds.Count == 0)
        {
            return;
        }

        // 'with' copies the record and changes only these fields: one constraint relaxed
        ProductQuery nearbyQuery = query with { SizeIds = nearbyIds, Limit = settings.PerType };
        List<Product> products = await _repository.SearchAsync(nearbyQuery, ct);

        foreach (var product in products)
        {
            // Same rule as the repository: stock, size and color on the SAME variant
            List<string> sizes = product.Variants
                .Where(v => v.Stock > 0
                         && nearbyIds.Contains(v.SizeId)
                         && (query.ColorId == null || v.ColorId == query.ColorId))
                .Select(v => v.Size)
                .DistinctBy(s => s.Id)
                .OrderBy(s => s.SortOrder)
                .Select(s => s.Name)
                .ToList();

            decimal price = _priceCalculator.GetDisplayPrice(product);   // never product.Price directly (D-06)
            alternatives.Add(new AlternativeDto(product.Id, product.Name, price, SizeNearby, sizes, null, null));

            _logger.LogInformation("Alternative {Reason}: product {ProductId} ({ProductName}), sizes {Sizes}",
                SizeNearby, product.Id, product.Name, sizes);
        }
    }

    // Price above maxPrice, up to maxPrice * (1 + tolerance%). Size and color stay as asked
    private async Task AddPriceAboveMaxAsync(ProductQuery query, AlternativeSettings settings,
                                             List<AlternativeDto> alternatives, CancellationToken ct)
    {
        decimal maxPrice = query.MaxPrice!.Value;   // checked for null in FindAsync
        decimal ceiling = maxPrice * (1 + settings.PriceTolerancePercent / 100);

        // Above maxPrice only: everything up to maxPrice was already searched and not found
        ProductQuery priceQuery = query with
        {
            MinPriceExclusive = maxPrice,
            MaxPrice = ceiling,
            Limit = settings.PerType
        };
        List<Product> products = await _repository.SearchAsync(priceQuery, ct);

        foreach (var product in products)
        {
            decimal price = _priceCalculator.GetDisplayPrice(product);
            decimal overBy = price - maxPrice;
            alternatives.Add(new AlternativeDto(product.Id, product.Name, price, PriceAboveMax, null, null, overBy));

            _logger.LogInformation("Alternative {Reason}: product {ProductId} ({ProductName}), over by {OverBy}",
                PriceAboveMax, product.Id, product.Name, overBy);
        }
    }

    // Any color except the requested one. Size and price stay as asked
    private async Task AddOtherColorAsync(ProductQuery query, AlternativeSettings settings,
                                          List<AlternativeDto> alternatives, CancellationToken ct)
    {
        ProductQuery colorQuery = query with
        {
            ColorId = null,
            ExcludeColorId = query.ColorId,
            Limit = settings.PerType
        };
        List<Product> products = await _repository.SearchAsync(colorQuery, ct);

        foreach (var product in products)
        {
            // Other colors in stock in the requested size (if one was asked), by name like facets (D-100)
            List<string> colors = product.Variants
                .Where(v => v.Stock > 0
                         && v.ColorId != query.ColorId
                         && (query.SizeIds == null || query.SizeIds.Contains(v.SizeId)))
                .Select(v => v.Color.Name)
                .Distinct()
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            decimal price = _priceCalculator.GetDisplayPrice(product);
            alternatives.Add(new AlternativeDto(product.Id, product.Name, price, OtherColor, null, colors, null));

            _logger.LogInformation("Alternative {Reason}: product {ProductId} ({ProductName}), colors {Colors}",
                OtherColor, product.Id, product.Name, colors);
        }
    }
}