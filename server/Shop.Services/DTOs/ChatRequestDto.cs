// הבקשה מה-client ל-POST /api/chat (API.md §1).
namespace Shop.Services.DTOs;

// Nullable on purpose: a missing field reaches ChatService and becomes INVALID_REQUEST
public record ChatRequestDto(string? SessionId, string? Message);