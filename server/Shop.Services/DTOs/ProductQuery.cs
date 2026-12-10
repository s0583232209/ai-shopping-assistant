//הקלט היחיד של החיפוש במסד: מה מחפשים, ולא איך (D-74). null פירושו "בלי סינון לפי השדה הזה"

namespace Shop.Services.DTOs;

public record ProductQuery(
    int? CategoryId,
    int? AudienceId,
    IReadOnlyList<int>? SizeIds,   // null = any size. alternatives (1.6) pass nearby sizes
    int? ColorId,
    int? ExcludeColorId,           // used by OTHER_COLOR (1.6)
    decimal? MinPriceExclusive,    // used by PRICE_ABOVE_MAX (1.6)
    decimal? MaxPrice,
    float[]? QueryVector,          // null = order by price. ranking from card 2.1
    int Limit);
