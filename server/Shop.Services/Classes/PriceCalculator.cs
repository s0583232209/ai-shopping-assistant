//מחשב את המחיר המוצג.היום זה המחיר מהמסד כמו שהוא. בהוספת מבצע משנים כאן, וגם את סינון המחיר ב-CatalogRepository (D-74).
using Shop.Domain.Entities;
using Shop.Services.Interfaces;

namespace Shop.Services.Classes
{
    public class PriceCalculator : IPriceCalculator
    {
        public decimal GetDisplayPrice(Product product)
        {

            return product.Price;
        }
    }
}
