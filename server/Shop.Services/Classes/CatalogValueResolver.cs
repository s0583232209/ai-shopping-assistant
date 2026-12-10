using Shop.Domain.Entities;
using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Interfaces;

namespace Shop.Services.Classes;

public class CatalogValueResolver
{
    private readonly ICatalogRepository _repository;
    private CatalogLookups? _lookups;   // loaded once per request (Scoped)


    public CatalogValueResolver(ICatalogRepository repository)
    {
        _repository = repository;
    }

    private async Task<CatalogLookups> GetLookupsAsync(CancellationToken ct)
    {
        if (_lookups == null)
        {
            _lookups = await _repository.GetLookupsAsync(ct);
        }
        return _lookups;
    }

    public async Task<int> ResolveCategoryIdAsync(string name, CancellationToken ct)
    {
        var lookups = await GetLookupsAsync(ct);
        foreach (var category in lookups.Categories)
        {
            if (category.Name == name) return category.Id;
        }
        throw new ToolValidationException("INVALID_VALUE", $"Unknown category '{name}'",
            "category", lookups.Categories.Select(c => c.Name).ToList());
    }

    public async Task<int> ResolveAudienceIdAsync(string name, CancellationToken ct)
    {
        var lookups = await GetLookupsAsync(ct);
        foreach (var audience in lookups.Audiences)
        {
            if (audience.Name == name) return audience.Id;
        }
        throw new ToolValidationException("INVALID_VALUE", $"Unknown audience '{name}'",
            "audience", lookups.Audiences.Select(a => a.Name).ToList());
    }

    public async Task<int> ResolveColorIdAsync(string name, CancellationToken ct)
    {
        var lookups = await GetLookupsAsync(ct);
        foreach (var color in lookups.Colors)
        {
            if (color.Name == name) return color.Id;
        }
        throw new ToolValidationException("INVALID_VALUE", $"Unknown color '{name}'",
            "color", lookups.Colors.Select(c => c.Name).ToList());
    }

    // Returns the whole Size: alternatives need SortOrder for "size +-1"
    public async Task<Size> ResolveSizeAsync(string name, CancellationToken ct)
    {
        var lookups = await GetLookupsAsync(ct);
        foreach (var size in lookups.Sizes)
        {
            if (size.Name == name) return size;
        }
        throw new ToolValidationException("INVALID_VALUE", $"Unknown size '{name}'",
            "size", lookups.Sizes.OrderBy(s => s.SortOrder).Select(s => s.Name).ToList());
    }
    // All sizes, for "size +-step" in AlternativesFinder. Same cached lookups: no extra query
    public async Task<List<Size>> GetSizesAsync(CancellationToken ct)
    {
        var lookups = await GetLookupsAsync(ct);
        return lookups.Sizes;

    }
}