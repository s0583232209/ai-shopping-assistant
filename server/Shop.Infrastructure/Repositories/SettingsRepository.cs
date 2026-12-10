// קורא את ההגדרות העסקיות של החנות מהטבלה StoreSettings (D-11).
// רק מביא שורות. איזה מפתח צריך ואיך מפרסרים אותו מחליט SettingsService (D-74).
using Microsoft.EntityFrameworkCore;
using Shop.Domain.Entities;
using Shop.Infrastructure.Data;
using Shop.Services.Interfaces;

namespace Shop.Infrastructure.Repositories;

public class SettingsRepository : ISettingsRepository
{
    private readonly AppDbContext _db;

    public SettingsRepository(AppDbContext db)
    {
        _db = db;
    }

    // All rows in one query. No cache: a change in the table applies on the next search (D-103)
    public async Task<List<StoreSetting>> GetAllAsync(CancellationToken ct)
    {
        return await _db.StoreSettings.AsNoTracking().ToListAsync(ct);
    }
}