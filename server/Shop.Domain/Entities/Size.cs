// מידה. SortOrder קובע את הסדר, ומאפשר חלופה של "מידה ±1" גם למידות שאינן מספרים (S, M, L).
// מידות נעליים ומידות ביגוד יושבות בטווחי SortOrder נפרדים (D-04).
namespace Shop.Domain.Entities;

public class Size
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
}
