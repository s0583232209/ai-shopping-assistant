using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Data;
using Shop.Services.DTOs;
using Shop.Services.Interfaces;
using Shop.Domain.Entities;
namespace Shop.Infrastructure.Repositories;

using Pgvector;
using Pgvector.EntityFrameworkCore;
public class CatalogRepository : ICatalogRepository
{
    private readonly AppDbContext _db;

    public CatalogRepository(AppDbContext db)
    {
        _db = db;
    }

    // No sorting here: FacetsService sorts, so the sort is unit-tested without a database
    public async Task<CatalogLookups> GetLookupsAsync(CancellationToken ct)
    {
        var categories = await _db.Categories.AsNoTracking().ToListAsync(ct);
        var audiences = await _db.Audiences.AsNoTracking().ToListAsync(ct);
        var colors = await _db.Colors.AsNoTracking().ToListAsync(ct);
        var sizes = await _db.Sizes.AsNoTracking().ToListAsync(ct);

        return new CatalogLookups(categories, audiences, colors, sizes);
    }
    // The one search query (SPEC 4.6). LINQ only, including the vector ranking (D-114).

     public async Task<List<Product>> SearchAsync(ProductQuery query, CancellationToken ct)
    {
        IQueryable<Product> products = _db.Products.AsNoTracking();

        if (query.CategoryId != null)
        {
            products = products.Where(p => p.CategoryId == query.CategoryId);
        }

        if (query.AudienceId != null)
        {
            products = products.Where(p => p.AudienceId == query.AudienceId);
        }

        // NOTE (D-74): filters by the stored Price column, while PriceCalculator decides the displayed price.
        // If the displayed price changes (e.g. a sale), update these two filters too.
        if (query.MaxPrice != null)
        {
            products = products.Where(p => p.Price <= query.MaxPrice);
        }

        if (query.MinPriceExclusive != null)
        {
            products = products.Where(p => p.Price > query.MinPriceExclusive);
        }

        // Stock, size and color must all match on the SAME variant ("white in 38, in stock").
        // Two separate Any() calls would accept white-in-37 plus black-in-38.
        List<int>? sizeIds = query.SizeIds?.ToList();
        int? colorId = query.ColorId;
        int? excludeColorId = query.ExcludeColorId;

        products = products.Where(p => p.Variants.Any(v =>
            v.Stock > 0
            && (sizeIds == null || sizeIds.Contains(v.SizeId))
            && (colorId == null || v.ColorId == colorId)
            && (excludeColorId == null || v.ColorId != excludeColorId)));

        // With text: nearest meaning first, after all the WHERE filters above (D-08).
        // Without text: by price (D-100). Id breaks ties, so the same query always returns the same order
        IOrderedQueryable<Product> ordered;
        if (query.QueryVector != null)
        {
            // Domain keeps float[] (D-81). EF.Property<Vector> reads the same column as a pgvector Vector,
            // so EF translates CosineDistance to "Embedding" <=> @vector in SQL (D-114).
            // Products without an embedding come last (D-115)
            var queryVector = new Vector(query.QueryVector);
            ordered = products
                .OrderBy(p => p.Embedding == null)
                .ThenBy(p => EF.Property<Vector>(p, nameof(Product.Embedding)).CosineDistance(queryVector))
                .ThenBy(p => p.Id);
        }
        else
        {
            ordered = products
                .OrderBy(p => p.Price)
                .ThenBy(p => p.Id);
        }

        return await ordered
            .Take(query.Limit)
            .Include(p => p.Category)
            .Include(p => p.Audience)
            .Include(p => p.Variants).ThenInclude(v => v.Size)
            .Include(p => p.Variants).ThenInclude(v => v.Color)
            .ToListAsync(ct);
    }
    

    // One product with ALL its variants, stock 0 included, so the model can say "sold out".
    public async Task<Product?> GetDetailsAsync(int productId, CancellationToken ct)
    {
        return await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Audience)
            .Include(p => p.Variants).ThenInclude(v => v.Size)
            .Include(p => p.Variants).ThenInclude(v => v.Color)
            .FirstOrDefaultAsync(p => p.Id == productId, ct);
    }

    // Chat cards (D-15). WHERE Id IN (...): one query for all the ids.
    // No order here: ProductCardBuilder orders by the ids it got from ai-service.
    public async Task<List<Product>> GetByIdsAsync(IReadOnlyList<int> ids, CancellationToken ct)
    {
        return await _db.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Include(p => p.Variants).ThenInclude(v => v.Size)
            .Include(p => p.Variants).ThenInclude(v => v.Color)
            .Include(p => p.Images)
            .ToListAsync(ct);
    }

    // Catalog page (D-76): all products. Ordered by Id, so the page looks the same on every load.
    public async Task<List<Product>> GetAllAsync(CancellationToken ct)
    {
        return await _db.Products
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .Include(p => p.Variants).ThenInclude(v => v.Size)
            .Include(p => p.Variants).ThenInclude(v => v.Color)
            .Include(p => p.Images)
            .ToListAsync(ct);
    }
}