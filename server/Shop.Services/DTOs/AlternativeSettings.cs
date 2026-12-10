// ההגדרות של החלופות, כפי שנקראו מ-StoreSettings (D-11, D-101).
// AlternativesFinder מקבל ערכים עם טיפוס ושם, ולא יודע מה שמות המפתחות במסד.
namespace Shop.Services.DTOs;

public record AlternativeSettings(
    decimal PriceTolerancePercent,   // e.g. 15 -> up to 15% above maxPrice
    int SizeStep,                    // e.g. 1 -> sizes with SortOrder +-1
    int PerType);                    // max products per reason