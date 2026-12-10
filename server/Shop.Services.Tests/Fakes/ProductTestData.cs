// מוצרים לבדיקות, שבנויים מטבלאות העזר של LookupTestData.
// הווריאנטים לא ממוינים בכוונה, כדי להוכיח שהקוד ממיין, ויש בהם מלאי 0, כדי להוכיח שהקוד מסנן.
using Shop.Domain.Entities;
using Shop.Services.DTOs;

namespace Shop.Services.Tests.Fakes;

public static class ProductTestData
{
    public const int ShirtId = 10;
    public const int TankTopId = 20;

    // חולצה: לבן קיים רק ב-S, ואזל. S אזל גם בשחור.
    // במלאי: XS ו-M, רק בשחור.
    public static Product CreateShirt(CatalogLookups lookups)
    {
        var product = new Product
        {
            Id = ShirtId,
            Name = "חולצה בסיסית",
            Description = "חולצת כותנה",
            Price = 80,
            Category = lookups.Categories.Single(c => c.Name == "חולצות"),
            Audience = lookups.Audiences.Single(a => a.Name == "נשים")
        };
        product.CategoryId = product.Category.Id;
        product.AudienceId = product.Audience.Id;

        product.Variants.Add(Variant(lookups, "M", "שחור", 3));
        product.Variants.Add(Variant(lookups, "S", "לבן", 0));
        product.Variants.Add(Variant(lookups, "XS", "שחור", 1));
        product.Variants.Add(Variant(lookups, "S", "שחור", 0));
        return product;
    }

    // גופייה: M קיים בשני צבעים, כדי לבדוק שמידה לא מופיעה פעמיים.
    public static Product CreateTankTop(CatalogLookups lookups)
    {
        var product = new Product
        {
            Id = TankTopId,
            Name = "גופייה",
            Description = "גופייה לקיץ",
            Price = 50,
            Category = lookups.Categories.Single(c => c.Name == "גופיות"),
            Audience = lookups.Audiences.Single(a => a.Name == "גברים")
        };
        product.CategoryId = product.Category.Id;
        product.AudienceId = product.Audience.Id;

        product.Variants.Add(Variant(lookups, "M", "שחור", 4));
        product.Variants.Add(Variant(lookups, "XS", "שחור", 1));
        product.Variants.Add(Variant(lookups, "M", "לבן", 2));
        return product;
    }

    private static ProductVariant Variant(CatalogLookups lookups, string size, string color, int stock)
    {
        var sizeEntity = lookups.Sizes.Single(s => s.Name == size);
        var colorEntity = lookups.Colors.Single(c => c.Name == color);
        return new ProductVariant
        {
            Size = sizeEntity,
            SizeId = sizeEntity.Id,
            Color = colorEntity,
            ColorId = colorEntity.Id,
            Stock = stock
        };
    }
}
