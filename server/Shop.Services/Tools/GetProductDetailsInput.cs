//הקלט של get_product_details. ProductId הוא nullable, כדי שנוכל להחזיר MISSING_FIELD כשהוא חסר (D-96)
namespace Shop.Services.Tools;

public record GetProductDetailsInput(int? ProductId);