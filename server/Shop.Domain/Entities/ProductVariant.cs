// שילוב של מוצר, מידה וצבע, עם המלאי שלו. המלאי שייך לשילוב, ולא לדגם (D-04).
namespace Shop.Domain.Entities;

public class ProductVariant
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int SizeId { get; set; }
    public Size Size { get; set; } = null!;

    public int ColorId { get; set; }
    public Color Color { get; set; } = null!;

    public int Stock { get; set; }
}
