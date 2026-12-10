// בדיקה ל-PriceCalculator: היום המחיר המוצג הוא המחיר מהמסד (D-06).
// כשיוסיפו מבצע, הבדיקה הזו תשתנה, ותזכיר לעדכן גם את סינון המחיר ב-CatalogRepository (D-74).
using Shop.Domain.Entities;
using Shop.Services.Classes;

namespace Shop.Services.Tests;

public class PriceCalculatorTests
{
    [Fact]
    public void GetDisplayPrice_ReturnsStoredPrice()
    {
        var calculator = new PriceCalculator();

        decimal price = calculator.GetDisplayPrice(new Product { Price = 279.90m });

        Assert.Equal(279.90m, price);
    }
}
