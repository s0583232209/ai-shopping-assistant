//שילוב אחד של מידה וצבע עם המלאי שלו, בתשובה של get_product_details. כולל מלאי 0, כדי שהמודל יוכל לומר "אזל"

namespace Shop.Services.DTOs;


public record VariantDto(string Size, string Color, int Stock);
