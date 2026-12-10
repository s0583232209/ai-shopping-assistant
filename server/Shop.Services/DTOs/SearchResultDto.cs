// התשובה של search_products: התאמות, חלופות, ומתי נבדק המלאי (D-10).
namespace Shop.Services.DTOs;

public record SearchResultDto(
    List<ProductMatchDto> Matches,
    List<AlternativeDto> Alternatives,   // only when Matches is empty
    DateTime CheckedAt);                 // UTC