// הקטלוג הקטן של בדיקות האינטגרציה. כל מוצר כאן קיים בשביל מקרה אחד, והמקרה כתוב לידו.
// המחירים שונים זה מזה, כדי שסדר התוצאות (לפי מחיר) יהיה ברור.
using Shop.Domain.Entities;
using Shop.Infrastructure.Data;

namespace Shop.Infrastructure.Tests;

public class TestCatalog
{
    public Category Sneakers { get; } = new() { Name = "נעלי ספורט" };
    public Category Shirts { get; } = new() { Name = "חולצות" };

    public Audience Women { get; } = new() { Name = "נשים" };
    public Audience Men { get; } = new() { Name = "גברים" };

    public Color White { get; } = new() { Name = "לבן" };
    public Color Black { get; } = new() { Name = "שחור" };

    public Size Size37 { get; } = new() { Name = "37", SortOrder = 37 };
    public Size Size38 { get; } = new() { Name = "38", SortOrder = 38 };
    public Size Size39 { get; } = new() { Name = "39", SortOrder = 39 };

    // ההתאמה היחידה לשאלה מהצ'קליסט: נעלי ספורט, נשים, לבן, 38, עד 300
    public Product RunnerMatch { get; private set; } = null!;

    // לבן ב-38 אזל (מלאי 0). שחור ב-38 יש
    public Product RunnerWhite38SoldOut { get; private set; } = null!;

    // לבן ב-38 יש, אבל המחיר 350, מעל 300
    public Product RunnerExpensive { get; private set; } = null!;

    // לבן ב-38 יש, אבל לגברים
    public Product RunnerForMen { get; private set; } = null!;

    // לבן ב-38 יש, אבל זו חולצה ולא נעל
    public Product ShirtWhite38 { get; private set; } = null!;

    // יש לבן (ב-37) ויש 38 (בשחור), אבל לא לבן ב-38 באותו וריאנט
    public Product RunnerWhiteAndSizeOnDifferentVariants { get; private set; } = null!;

    // כל הווריאנטים במלאי 0: לא חוזר באף חיפוש
    public Product RunnerAllSoldOut { get; private set; } = null!;

    public void AddTo(AppDbContext db)
    {
        RunnerMatch = NewProduct("Runner Match", 250, Sneakers, Women,
            (Size38, White, 3), (Size39, Black, 2));
        RunnerWhite38SoldOut = NewProduct("Runner White 38 Sold Out", 280, Sneakers, Women,
            (Size38, White, 0), (Size38, Black, 4));
        RunnerExpensive = NewProduct("Runner Expensive", 350, Sneakers, Women,
            (Size38, White, 5));
        RunnerForMen = NewProduct("Runner For Men", 200, Sneakers, Men,
            (Size38, White, 2));
        ShirtWhite38 = NewProduct("Shirt White 38", 100, Shirts, Women,
            (Size38, White, 1));
        RunnerWhiteAndSizeOnDifferentVariants = NewProduct("Runner Split Variants", 260, Sneakers, Women,
            (Size37, White, 4), (Size38, Black, 1));
        RunnerAllSoldOut = NewProduct("Runner All Sold Out", 240, Sneakers, Women,
            (Size38, White, 0), (Size39, Black, 0));

        // טבלאות העזר נשמרות דרך הקשרים מהמוצרים, ולא צריך להוסיף אותן בנפרד
        db.Products.AddRange(RunnerMatch, RunnerWhite38SoldOut, RunnerExpensive, RunnerForMen,
            ShirtWhite38, RunnerWhiteAndSizeOnDifferentVariants, RunnerAllSoldOut);
    }

    private static Product NewProduct(string name, decimal price, Category category, Audience audience,
        params (Size Size, Color Color, int Stock)[] variants)
    {
        var product = new Product
        {
            Name = name,
            Description = name,
            Price = price,
            Category = category,
            Audience = audience
        };
        foreach (var (size, color, stock) in variants)
        {
            product.Variants.Add(new ProductVariant { Size = size, Color = color, Stock = stock });
        }
        return product;
    }
}
