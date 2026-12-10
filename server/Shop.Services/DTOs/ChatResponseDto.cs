// התשובה של POST /api/chat ל-client (API.md §1).
namespace Shop.Services.DTOs;

public record ChatResponseDto(string Reply, List<ProductCardDto> Products);