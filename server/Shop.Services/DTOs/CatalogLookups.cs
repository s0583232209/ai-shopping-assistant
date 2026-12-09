using Shop.Domain.Entities;

namespace Shop.Services.DTOs;

public record CatalogLookups(
    List<Category> Categories,
    List<Audience> Audiences,
    List<Color> Colors,
    List<Size> Sizes);