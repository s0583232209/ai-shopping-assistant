// מוצר בקטלוג. המחיר ברמת המוצר (D-06), והמלאי ברמת הווריאנט (D-04).
namespace Shop.Domain.Entities;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    // המחיר הגולמי מהמסד. המחיר שמוצג ללקוח עובר תמיד דרך IPriceCalculator (D-06)
    public decimal Price { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int AudienceId { get; set; }
    public Audience Audience { get; set; } = null!;

    // ה-embedding של המוצר, לדירוג לפי תיאור חופשי (D-08).
    // float[] ולא הטיפוס הווקטורי של ספק מסד, כדי ש-Domain לא יהיה תלוי בספריית מסד (D-81).
    // NULL עד שה-embeddings מחושבים (כרטיס 2.1)
    public float[]? Embedding { get; set; }

    public List<ProductVariant> Variants { get; set; } = new();
    public List<ProductImage> Images { get; set; } = new();
}
