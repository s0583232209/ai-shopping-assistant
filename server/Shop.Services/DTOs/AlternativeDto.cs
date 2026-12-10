// חלופה אחת כשאין התאמה (D-11). כל חלופה מרפה תנאי אחד, ומציגה רק את השדה שלה:
// SIZE_NEARBY -> sizes, PRICE_ABOVE_MAX -> overBy, OTHER_COLOR -> colors (D-101, D-102)
using System.Text.Json.Serialization;

namespace Shop.Services.DTOs;

public record AlternativeDto(
    int ProductId,
    string Name,
    decimal Price,
    string Reason,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    List<string>? Sizes,      // only for SIZE_NEARBY: all nearby sizes in stock, by SortOrder
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    List<string>? Colors,     // only for OTHER_COLOR: all other colors in stock, by name
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    decimal? OverBy);         // only for PRICE_ABOVE_MAX: price - maxPrice