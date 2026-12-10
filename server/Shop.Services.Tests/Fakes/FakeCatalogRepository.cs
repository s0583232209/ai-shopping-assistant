// מסד מזויף לבדיקות (D-78: fakes כתובים ביד, בלי מסד).
// לא מסנן כלום: מחזיר את המוצרים שקיבל, ושומר את ה-ProductQuery שנשלח אליו.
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

    // ה-ProductQuery האחרון שנשלח ל-SearchAsync. null אם לא קראו לו
    public ProductQuery? LastQuery { get; private set; }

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
        LastQuery = query;
        return Task.FromResult(_products.ToList());
    }

    public Task<Product?> GetDetailsAsync(int productId, CancellationToken ct)
    {
        Product? product = _products.FirstOrDefault(p => p.Id == productId);
        return Task.FromResult(product);
    }
}
