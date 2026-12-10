// בדיקות ל-SettingsService: קריאת שלושת המפתחות (D-101), בלי מטמון (D-103),
// ותקלת תצורה (מפתח חסר, ערך לא מספרי או מחוץ לטווח) זורקת InvalidOperationException, כלומר 500 (D-13).
using Shop.Services.Classes;
using Shop.Services.Tests.Fakes;

namespace Shop.Services.Tests;

public class SettingsServiceTests
{
    [Fact]
    public async Task GetAlternativeSettings_ReadsTheThreeKeys()
    {
        var service = new SettingsService(FakeSettingsRepository.WithDefaults());

        var settings = await service.GetAlternativeSettingsAsync(CancellationToken.None);

        Assert.Equal(15m, settings.PriceTolerancePercent);
        Assert.Equal(1, settings.SizeStep);
        Assert.Equal(1, settings.PerType);
    }

    [Fact]
    public async Task GetAlternativeSettings_DecimalPointIsDot_WhateverTheCulture()
    {
        var repository = FakeSettingsRepository.WithDefaults();
        repository.Set("AlternativePriceTolerancePercent", "12.5");
        var service = new SettingsService(repository);

        var settings = await service.GetAlternativeSettingsAsync(CancellationToken.None);

        Assert.Equal(12.5m, settings.PriceTolerancePercent);
    }

    // בדיקת הצ'קליסט: שינוי ב-StoreSettings משפיע כבר בקריאה הבאה, בלי הפעלה מחדש
    [Fact]
    public async Task GetAlternativeSettings_NoCache_ChangeAppliesOnNextCall()
    {
        var repository = FakeSettingsRepository.WithDefaults();
        var service = new SettingsService(repository);

        var before = await service.GetAlternativeSettingsAsync(CancellationToken.None);
        repository.Set("AlternativePriceTolerancePercent", "20");
        var after = await service.GetAlternativeSettingsAsync(CancellationToken.None);

        Assert.Equal(15m, before.PriceTolerancePercent);
        Assert.Equal(20m, after.PriceTolerancePercent);
        Assert.Equal(2, repository.GetAllCallCount);
    }

    [Theory]
    [InlineData("AlternativePriceTolerancePercent")]
    [InlineData("AlternativeSizeStep")]
    [InlineData("AlternativesPerType")]
    public async Task GetAlternativeSettings_MissingKey_Throws(string key)
    {
        var repository = FakeSettingsRepository.WithDefaults();
        repository.Remove(key);
        var service = new SettingsService(repository);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetAlternativeSettingsAsync(CancellationToken.None));

        Assert.Contains(key, ex.Message);
    }

    [Theory]
    [InlineData("AlternativePriceTolerancePercent", "abc")]
    [InlineData("AlternativeSizeStep", "1.5")]      // must be a whole number
    [InlineData("AlternativesPerType", "")]
    public async Task GetAlternativeSettings_NotANumber_Throws(string key, string value)
    {
        var repository = FakeSettingsRepository.WithDefaults();
        repository.Set(key, value);
        var service = new SettingsService(repository);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetAlternativeSettingsAsync(CancellationToken.None));

        Assert.Contains(key, ex.Message);
    }

    // מספר תקין אבל לא הגיוני. למשל PerType = 0 היה מבטל את החלופות בשקט
    [Theory]
    [InlineData("AlternativePriceTolerancePercent", "0")]
    [InlineData("AlternativePriceTolerancePercent", "-5")]
    [InlineData("AlternativeSizeStep", "0")]
    [InlineData("AlternativesPerType", "0")]
    public async Task GetAlternativeSettings_OutOfRange_Throws(string key, string value)
    {
        var repository = FakeSettingsRepository.WithDefaults();
        repository.Set(key, value);
        var service = new SettingsService(repository);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetAlternativeSettingsAsync(CancellationToken.None));

        Assert.Contains(key, ex.Message);
    }
}
