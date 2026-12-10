// התשובה של search_products: התאמות, חלופות, ומתי נבדק המלאי (D-10).
using System.Text.Json.Serialization;

namespace Shop.Services.DTOs;



public record SearchResultDto(
    List<ProductMatchDto> Matches,
    List<AlternativeDto> Alternatives,   // only when Matches is empty
    DateTime CheckedAt,                  // UTC
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? TextRanking);                // "applied" / "unavailable"; null (omitted) when no text (D-115)