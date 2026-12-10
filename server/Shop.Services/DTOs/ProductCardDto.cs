// כרטיס מוצר שה-client מציג, בצ'אט ובקטלוג (API.md §1). ייבנה ב-ProductCardBuilder מכרטיס 2.4.
namespace Shop.Services.DTOs;

public record ProductCardDto(
    int ProductId,
    string Name,
    decimal Price,                 // always from IPriceCalculator (D-06)
    string ImageUrl,
    List<string> AvailableSizes,   // stock > 0 only
    List<string> AvailableColors); // stock > 0 only