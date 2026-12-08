// תמונת מוצר. ColorId = NULL היא התמונה הכללית של המוצר.
// טבלה ולא עמודה, כדי שתמונה לכל צבע תתווסף בלי לשנות סכמה (D-05).
namespace Shop.Domain.Entities;

public class ProductImage
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int? ColorId { get; set; }
    public Color? Color { get; set; }

    public string Url { get; set; } = "";
}
