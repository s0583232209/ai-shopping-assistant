// מסד מזויף לבדיקות: מחזיר טבלאות עזר קבועות, וסופר כמה פעמים קראו לו (D-78: fakes כתובים ביד, בלי מסד).
using Shop.Services.DTOs;
using Shop.Services.Interfaces;

namespace Shop.Services.Tests.Fakes;

public class FakeCatalogRepository : ICatalogRepository
{
    private readonly CatalogLookups _lookups;

    // בעזרת המונה בודקים שה-resolver פונה למסד רק פעם אחת בבקשה
    public int GetLookupsCallCount { get; private set; }

    public FakeCatalogRepository(CatalogLookups lookups)
    {
        _lookups = lookups;
    }

    public Task<CatalogLookups> GetLookupsAsync(CancellationToken ct)
    {
        GetLookupsCallCount++;
        return Task.FromResult(_lookups);
    }
}
