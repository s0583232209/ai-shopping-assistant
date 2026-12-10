// בונה את שירותי החיפוש כמו ש-DI בונה אותם בייצור, רק עם fakes במקום המסד.
// כך כל הבדיקות שצריכות ProductSearchService או AlternativesFinder לא משכפלות את השרשרת.
using Microsoft.Extensions.Logging.Abstractions;
using Shop.Services.Classes;

namespace Shop.Services.Tests.Fakes;

public static class TestServices
{
    // NullLogger: logger that writes nothing. The log lines are not what these tests check
    public static AlternativesFinder CreateAlternativesFinder(FakeCatalogRepository repository,
        FakeSettingsRepository? settings = null)
    {
        return new AlternativesFinder(
            repository,
            new SettingsService(settings ?? FakeSettingsRepository.WithDefaults()),
            new CatalogValueResolver(repository),
            new FakePriceCalculator(),
            NullLogger<AlternativesFinder>.Instance);
    }

    // embedding: אם לא נשלח, נוצר fake חדש שמחזיר וקטור קבוע. בדיקה שבודקת את הקריאות שולחת אחד משלה
    public static ProductSearchService CreateSearchService(FakeCatalogRepository repository,
        FakeSettingsRepository? settings = null, FakeEmbeddingService? embedding = null)
    {
        // One resolver per request, shared like Scoped in production
        var resolver = new CatalogValueResolver(repository);
        var finder = new AlternativesFinder(
            repository,
            new SettingsService(settings ?? FakeSettingsRepository.WithDefaults()),
            resolver,
            new FakePriceCalculator(),
            NullLogger<AlternativesFinder>.Instance);

        return new ProductSearchService(repository, resolver, new FakePriceCalculator(), finder,
            embedding ?? new FakeEmbeddingService(), NullLogger<ProductSearchService>.Instance);
    }
}
