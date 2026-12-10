// המקום האחד שקובע את המחיר שמוצג ללקוח (D-06). כל מחיר שיוצא מה-server עובר דרכו.
using Shop.Domain.Entities;

namespace Shop.Services.Interfaces;

public interface IPriceCalculator
{
    decimal GetDisplayPrice(Product product);
}