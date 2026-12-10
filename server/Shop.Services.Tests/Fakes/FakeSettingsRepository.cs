// טבלת StoreSettings מזויפת לבדיקות (D-78): מחזירה את השורות שהבדיקה קבעה, בלי מסד.
// אפשר לשנות את השורות בין קריאות, כדי לבדוק שאין מטמון (D-103).
using Shop.Domain.Entities;
using Shop.Services.Interfaces;

namespace Shop.Services.Tests.Fakes;

public class FakeSettingsRepository : ISettingsRepository
{
    public List<StoreSetting> Rows { get; } = new();

    public int GetAllCallCount { get; private set; }

    // The three keys of D-101 with the values from SeedData.json
    public static FakeSettingsRepository WithDefaults()
    {
        var repository = new FakeSettingsRepository();
        repository.Set("AlternativePriceTolerancePercent", "15");
        repository.Set("AlternativeSizeStep", "1");
        repository.Set("AlternativesPerType", "1");
        return repository;
    }

    // Adds the key, or replaces its value if it already exists
    public void Set(string key, string value)
    {
        Rows.RemoveAll(r => r.Key == key);
        Rows.Add(new StoreSetting { Key = key, Value = value });
    }

    public void Remove(string key)
    {
        Rows.RemoveAll(r => r.Key == key);
    }

    public Task<List<StoreSetting>> GetAllAsync(CancellationToken ct)
    {
        GetAllCallCount++;
        return Task.FromResult(Rows.ToList());
    }
}
