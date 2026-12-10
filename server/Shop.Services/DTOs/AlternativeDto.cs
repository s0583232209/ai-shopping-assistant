//חלופה אחת כשאין התאמה. בכרטיס 1.5 הרשימה תמיד ריקה. החישוב מגיע בכרטיס 1.6 (D-100)
namespace Shop.Services.DTOs;

public record AlternativeDto(
    int ProductId,
    string Name,
    decimal Price,
    string Reason,      // SIZE_NEARBY, PRICE_ABOVE_MAX, OTHER_COLOR
    string? Size,       // only for SIZE_NEARBY
    string? Color,      // only for OTHER_COLOR
    decimal? OverBy);   // only for PRICE_ABOVE_MAX