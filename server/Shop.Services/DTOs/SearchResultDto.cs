// התשובה של search_products: התאמות, חלופות, ומתי נבדק המלאי (D-10).
namespace Shop.Services.DTOs;

public record SearchResultDto(
    List<ProductMatchDto> Matches,
    List<AlternativeDto> Alternatives,   // always empty until card 1.6
    DateTime CheckedAt);                 // UTC