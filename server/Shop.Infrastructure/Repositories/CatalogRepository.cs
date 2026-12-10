using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Data;
using Shop.Services.DTOs;
using Shop.Services.Interfaces;
using Shop.Domain.Entities;
namespace Shop.Infrastructure.Repositories;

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
    // The one search query (SPEC 4.6). LINQ only; vector ranking comes in card 2.1.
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

        // query.QueryVector is ignored until card 2.1: order by price (D-100).
        // Id breaks ties, so the same query always returns the same order.
        return await products
            .OrderBy(p => p.Price)
            .ThenBy(p => p.Id)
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
}