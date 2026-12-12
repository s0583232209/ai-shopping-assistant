using Shop.Domain.Entities;
using Shop.Services.DTOs;

namespace Shop.Services.Interfaces;

public interface ICatalogRepository
{
    Task<CatalogLookups> GetLookupsAsync(CancellationToken ct);

    // The one search query. Returns at most query.Limit products, cheapest first,
    // with Category, Audience and ALL variants (with Size and Color) loaded.
    Task<List<Product>> SearchAsync(ProductQuery query, CancellationToken ct);

    // One product with Category, Audience and all variants (stock 0 included). null if not found.
    Task<Product?> GetDetailsAsync(int productId, CancellationToken ct);

       // Chat cards: the products with these ids, with variants (Size, Color) and images.
    // The order is NOT guaranteed. ProductCardBuilder puts them in the order of the ids.
    // An id that does not exist is simply missing from the result.
    Task<List<Product>> GetByIdsAsync(IReadOnlyList<int> ids, CancellationToken ct);

    // Catalog page: all products, with variants (Size, Color) and images. No paging (D-76).
    Task<List<Product>> GetAllAsync(CancellationToken ct);
}