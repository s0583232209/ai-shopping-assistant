//הקלט של search_products, כמו שהמודל שולח אותו. השמות כאן חייבים להיות זהים לשמות בסכמה (D-12). text יתווסף בכרטיס 2.1 (D-100).
namespace Shop.Services.Tools;

public record SearchProductsInput(
    string? Category,
    string? Audience,
    string? Size,
    string? Color,
    decimal? MaxPrice,
    string? Text,
    string[]? Strict,
    int? Limit);