// קטגוריית מוצר (למשל "נעלי ספורט"). טבלת עזר: הערכים החוקיים שהמודל מקבל ב-facets (D-04, D-09).
namespace Shop.Domain.Entities;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
