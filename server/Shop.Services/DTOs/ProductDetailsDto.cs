//התשובה של get_product_details: כל פרטי המוצר וכל הווריאנטים שלו (D-10)
namespace Shop.Services.DTOs;

public record ProductDetailsDto(
    int ProductId,
    string Name,
    decimal Price,
    string Description,
    string Category,
    string Audience,
    List<VariantDto> Variants,
    DateTime CheckedAt);   // UTC
