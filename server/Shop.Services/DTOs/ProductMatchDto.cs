namespace Shop.Services.DTOs;

public record ProductMatchDto(
    int ProductId,
    string Name,
    decimal Price,
    string Category,
    string Audience,
    List<string> AvailableSizes,
    List<string> AvailableColors);