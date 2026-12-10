// מחשבון מחיר מזויף: מחזיר מחיר ששונה בכוונה מ-Price.
// אם בפלט מופיע Price + 1000, המחיר עבר דרך IPriceCalculator. אם מופיע Price, מישהו לקח אותו ישירות מהישות (D-06).
using Shop.Domain.Entities;
using Shop.Services.Interfaces;

namespace Shop.Services.Tests.Fakes;

public class FakePriceCalculator : IPriceCalculator
{
    public const decimal Markup = 1000;

    public decimal GetDisplayPrice(Product product)
    {
        return product.Price + Markup;
    }
}
