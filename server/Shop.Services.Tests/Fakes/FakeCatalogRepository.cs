// מסד מזויף לבדיקות (D-78: fakes כתובים ביד, בלי מסד).
// לא מסנן כלום. כברירת מחדל מחזיר את המוצרים שקיבל, ושומר כל ProductQuery שנשלח אליו.
// בבדיקות החלופות, OnSearch קובע מה חוזר לכל שאילתה, כי יש כמה שאילתות בבקשה אחת (D-74).
// השאילתה עצמה נבדקת מול מסד אמיתי ב-Shop.Infrastructure.Tests. כאן בודקים רק מה Services שולח ומה הוא עושה עם התוצאה.
using Shop.Domain.Entities;
using Shop.Services.DTOs;
using Shop.Services.Interfaces;

namespace Shop.Services.Tests.Fakes;

public class FakeCatalogRepository : ICatalogRepository
{
    private readonly CatalogLookups _lookups;
    private readonly List<Product> _products;

    // בעזרת המונה בודקים שה-resolver פונה למסד רק פעם אחת בבקשה
    public int GetLookupsCallCount { get; private set; }

    // כל ה-ProductQuery שנשלחו ל-SearchAsync, לפי הסדר
    public List<ProductQuery> Queries { get; } = new();

    // ה-ProductQuery האחרון שנשלח ל-SearchAsync. null אם לא קראו לו
    public ProductQuery? LastQuery => Queries.Count == 0 ? null : Queries[^1];

    // אם נקבע, מחליט מה חוזר לכל שאילתה. אחרת חוזרים כל המוצרים
    public Func<ProductQuery, List<Product>>? OnSearch { get; set; }

    public FakeCatalogRepository(CatalogLookups lookups, List<Product>? products = null)
    {
        _lookups = lookups;
        _products = products ?? new List<Product>();
    }

    public Task<CatalogLookups> GetLookupsAsync(CancellationToken ct)
    {
        GetLookupsCallCount++;
        return Task.FromResult(_lookups);
    }

    public Task<List<Product>> SearchAsync(ProductQuery query, CancellationToken ct)
    {
        Queries.Add(query);
        List<Product> result = OnSearch != null ? OnSearch(query) : _products.ToList();
        return Task.FromResult(result);
    }

    public Task<Product?> GetDetailsAsync(int productId, CancellationToken ct)
    {
        Product? product = _products.FirstOrDefault(p => p.Id == productId);
        return Task.FromResult(product);
    }

    // בעזרת המונה בודקים ש-ProductCardBuilder לא פונה למסד כשאין מזהים
    public int GetByIdsCallCount { get; private set; }

    public Task<List<Product>> GetByIdsAsync(IReadOnlyList<int> ids, CancellationToken ct)
    {
        GetByIdsCallCount++;
        // מחזיר בסדר הפוך בכוונה: מסד אמיתי לא מבטיח סדר, וכך מוכיחים ש-ProductCardBuilder ממיין לפי ה-ids
        List<Product> result = _products.Where(p => ids.Contains(p.Id)).Reverse().ToList();
        return Task.FromResult(result);
    }

    public Task<List<Product>> GetAllAsync(CancellationToken ct)
    {
        return Task.FromResult(_products.ToList());
    }
}
