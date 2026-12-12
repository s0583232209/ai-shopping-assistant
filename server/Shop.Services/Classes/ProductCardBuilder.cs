// המקום היחיד שבונה כרטיסי מוצר (D-15, D-76): לצ'אט, לפי המזהים שחזרו מ-ai-service, ולדף הקטלוג.
// הכול מהמסד: המחיר דרך IPriceCalculator (D-06), התמונה דרך ImageSelector (D-05), ורק מידות וצבעים שיש במלאי.
using Shop.Domain.Entities;
using Shop.Services.DTOs;
using Shop.Services.Interfaces;

namespace Shop.Services.Classes;

public class ProductCardBuilder
{
    private readonly ICatalogRepository _repository;
    private readonly IPriceCalculator _priceCalculator;
    private readonly ImageSelector _imageSelector;

    public ProductCardBuilder(ICatalogRepository repository, IPriceCalculator priceCalculator,
                              ImageSelector imageSelector)
    {
        _repository = repository;
        _priceCalculator = priceCalculator;
        _imageSelector = imageSelector;
    }

    // Chat cards, in the order of the ids (the order the model mentioned the products)
    public async Task<List<ProductCardDto>> BuildAsync(IReadOnlyList<int> ids, CancellationToken ct)
    {
        // Most answers mention no product: no need to go to the database
        if (ids.Count == 0)
        {
            return new List<ProductCardDto>();
        }

        List<Product> products = await _repository.GetByIdsAsync(ids, ct);

        // id -> product, so each id is found directly
        Dictionary<int, Product> productsById = products.ToDictionary(p => p.Id);

        var cards = new List<ProductCardDto>();
        foreach (int id in ids)
        {
            // An id that is not in the database (e.g. deleted since the search) gets no card
            if (productsById.TryGetValue(id, out Product? product))
            {
                cards.Add(ToCard(product));
            }
        }
        return cards;
    }

    // Catalog page: all products (D-76)
    public async Task<List<ProductCardDto>> BuildCatalogAsync(CancellationToken ct)
    {
        List<Product> products = await _repository.GetAllAsync(ct);
        return products.Select(ToCard).ToList();
    }

    private ProductCardDto ToCard(Product product)
    {
        // Only combinations that are in stock
        var inStock = product.Variants.Where(v => v.Stock > 0).ToList();

        // Sizes by SortOrder (36, 37... / XS, S, M), colors by name: same rule as the search results (D-94)
        var sizes = inStock
            .Select(v => v.Size)
            .DistinctBy(s => s.Id)
            .OrderBy(s => s.SortOrder)
            .Select(s => s.Name)
            .ToList();

        var colors = inStock
            .Select(v => v.Color.Name)
            .Distinct()
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        return new ProductCardDto(
            product.Id,
            product.Name,
            _priceCalculator.GetDisplayPrice(product),        // never product.Price directly (D-06)
            _imageSelector.Select(product.Images, null),     // null: only general images for now (D-05)
            sizes,
            colors);
    }
}