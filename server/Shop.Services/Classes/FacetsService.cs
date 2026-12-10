using Shop.Services.DTOs;
using Shop.Services.Interfaces;
namespace Shop.Services.Classes;

public class FacetsService
{
    private readonly ICatalogRepository _repository;

    public FacetsService(ICatalogRepository repository)
    {
        _repository = repository;
    }

    public async Task<FacetsDto> GetAsync(CancellationToken ct)
    {
        CatalogLookups lookups = await _repository.GetLookupsAsync(ct);

        // Sizes by SortOrder (36, 37... / XS, S, M), everything else by name
        var categories = lookups.Categories.OrderBy(c => c.Name, StringComparer.Ordinal).Select(c => c.Name).ToList();
        var audiences = lookups.Audiences.OrderBy(a => a.Name, StringComparer.Ordinal).Select(a => a.Name).ToList();
        var colors = lookups.Colors.OrderBy(c => c.Name, StringComparer.Ordinal).Select(c => c.Name).ToList();
        var sizes = lookups.Sizes.OrderBy(s => s.SortOrder).Select(s => s.Name).ToList();

        return new FacetsDto(categories, audiences, colors, sizes);
    }
}