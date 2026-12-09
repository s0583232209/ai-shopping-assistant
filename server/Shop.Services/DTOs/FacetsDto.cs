
namespace Shop.Services.DTOs;

public record FacetsDto(
    List<string> Categories,
    List<string> Audiences,
    List<string> Colors,
    List<string> Sizes);

