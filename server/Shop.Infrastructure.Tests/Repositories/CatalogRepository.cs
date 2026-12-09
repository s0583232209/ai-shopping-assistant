using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Data;
using Shop.Services.DTOs;
using Shop.Services.Interfaces;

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
}