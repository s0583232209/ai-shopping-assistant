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

    // GetByIdsAsync, GetAllAsync: chat and catalog cards (later cards)
}