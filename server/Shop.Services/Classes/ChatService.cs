// מטפל בהודעת צ'אט: ולידציה, וקריאה ל-ai-service (SPEC §4.4). גרסה רזה של כרטיס 1.7ב:
// ההיסטוריה, השמירה והכרטיסים נוספים בכרטיס 2.4, ובדיקת האורך בכרטיס 3.2.
using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Interfaces;

namespace Shop.Services.Classes;

public class ChatService
{
    private readonly IAiServiceClient _aiServiceClient; 

    public ChatService(IAiServiceClient aiServiceClient)
    {
        _aiServiceClient = aiServiceClient;
    }

    public async Task<ChatResponseDto> HandleAsync(ChatRequestDto request, string requestId,
                                                   CancellationToken ct)
    {
        // sessionId must be a UUID (D-18). TryParse returns false for null, empty or bad format
        if (!Guid.TryParse(request.SessionId, out _))
        {
            throw new ChatValidationException("INVALID_REQUEST", ErrorMessages.InvalidRequest);
        }

        // Message must not be empty after trimming spaces
        string message = request.Message?.Trim() ?? "";
        if (message.Length == 0)
        {
            throw new ChatValidationException("INVALID_REQUEST", ErrorMessages.InvalidRequest);
        }

        // History comes from the database from card 2.4. Until then, every message stands alone
        var history = new List<HistoryMessageDto>();

        // On failure the client throws AiServiceUnavailableException, and it goes up as is (503)
        AiChatResultDto result = await _aiServiceClient.ChatAsync(history, message, requestId, ct);

        // Product cards are built from result.ProductIds from card 2.4
        return new ChatResponseDto(result.Reply, new List<ProductCardDto>());
    }
}