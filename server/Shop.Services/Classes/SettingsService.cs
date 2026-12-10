// קורא את ההגדרות של החלופות מ-StoreSettings, ומוודא שהן תקינות (D-11, D-101).
// נקרא רק כשאין התאמות, ובלי מטמון, ולכן שינוי במסד משפיע כבר בחיפוש הבא (D-103).
using System.Globalization;
using Shop.Domain.Entities;
using Shop.Services.DTOs;
using Shop.Services.Interfaces;

namespace Shop.Services.Classes;

public class SettingsService
{
    // Key names in the StoreSettings table (D-101)
    private const string PriceToleranceKey = "AlternativePriceTolerancePercent";
    private const string SizeStepKey = "AlternativeSizeStep";
    private const string PerTypeKey = "AlternativesPerType";

    private readonly ISettingsRepository _settingsRepository;

    public SettingsService(ISettingsRepository settingsRepository)
    {
        _settingsRepository = settingsRepository;
    }

    // A missing or invalid value is a configuration fault: the model cannot fix it,
    // so it is InvalidOperationException -> 500 without details, and logged (D-13)
    public async Task<AlternativeSettings> GetAlternativeSettingsAsync(CancellationToken ct)
    {
        List<StoreSetting> rows = await _settingsRepository.GetAllAsync(ct);
        Dictionary<string, string> values = rows.ToDictionary(s => s.Key, s => s.Value);

        decimal tolerance = ReadDecimal(values, PriceToleranceKey);
        int sizeStep = ReadInt(values, SizeStepKey);
        int perType = ReadInt(values, PerTypeKey);

        // Parsing checks it is a number. This checks the number makes sense:
        // e.g. PerType = 0 would send Limit = 0 and silently never return alternatives
        if (tolerance <= 0)
        {
            throw new InvalidOperationException($"{PriceToleranceKey} must be greater than 0, got {tolerance}");
        }
        if (sizeStep < 1)
        {
            throw new InvalidOperationException($"{SizeStepKey} must be at least 1, got {sizeStep}");
        }
        if (perType < 1)
        {
            throw new InvalidOperationException($"{PerTypeKey} must be at least 1, got {perType}");
        }

        return new AlternativeSettings(tolerance, sizeStep, perType);
    }

    // InvariantCulture: the decimal point is always '.', whatever the server's regional settings are
    private static decimal ReadDecimal(Dictionary<string, string> values, string key)
    {
        if (!values.TryGetValue(key, out string? text))
        {
            throw new InvalidOperationException($"StoreSettings key '{key}' is missing");
        }
        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
        {
            throw new InvalidOperationException($"StoreSettings key '{key}' is not a number: '{text}'");
        }
        return value;
    }

    private static int ReadInt(Dictionary<string, string> values, string key)
    {
        if (!values.TryGetValue(key, out string? text))
        {
            throw new InvalidOperationException($"StoreSettings key '{key}' is missing");
        }
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            throw new InvalidOperationException($"StoreSettings key '{key}' is not a whole number: '{text}'");
        }
        return value;
    }
}