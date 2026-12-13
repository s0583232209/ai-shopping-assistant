// מטפל בהודעת צ'אט (SPEC §4.4): ולידציה, היסטוריה, קריאה ל-ai-service, שמירה וכרטיסים.
// שמירה גם כשהלולאה נכשלה (D-35), כדי שהשיחה במסד תתאים למה שהלקוח ראה. ai-service לא זמין: לא נשמר דבר.
using Microsoft.Extensions.Options;
using Shop.Domain.Entities;
using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Interfaces;
using Shop.Services.Options;

namespace Shop.Services.Classes;

public class ChatService
{
    private readonly IAiServiceClient _aiServiceClient;
    private readonly IChatHistoryRepository _historyRepository;
    private readonly ProductCardBuilder _cardBuilder;
    private readonly ChatOptions _options;

    public ChatService(IAiServiceClient aiServiceClient, IChatHistoryRepository historyRepository,
                       ProductCardBuilder cardBuilder, IOptions<ChatOptions> options)
    {
        _aiServiceClient = aiServiceClient;
        _historyRepository = historyRepository;
        _cardBuilder = cardBuilder;
        _options = options.Value;   // .Value = the filled settings object
    }

    public async Task<ChatResponseDto> HandleAsync(ChatRequestDto request, string requestId,
                                                   CancellationToken ct)
    {
        // sessionId must be a UUID (D-18). TryParse returns false for null, empty or bad format
        if (!Guid.TryParse(request.SessionId, out Guid sessionId))
        {
            throw new ChatValidationException("INVALID_REQUEST", ErrorMessages.InvalidRequest);
        }

        // Message must not be empty after trimming spaces
        string message = request.Message?.Trim() ?? "";
        if (message.Length == 0)
        {
            throw new ChatValidationException("INVALID_REQUEST", ErrorMessages.InvalidRequest);
        }

        // Too long: rejected before the history and before ai-service, so it costs nothing (D-20)
        if (message.Length > _options.MaxMessageLength)
        {
            throw new ChatValidationException("MESSAGE_TOO_LONG", ErrorMessages.MessageTooLong);
        }

        // The time the customer's message arrived. The answer is saved later, so it sorts after it
        DateTime receivedAt = DateTime.UtcNow;

        // 1. The recent conversation, oldest first. Assistant answers keep their [P12] markers (D-17),
        //    so the model understands "this one" in a follow-up question
        List<ChatMessage> recent = await _historyRepository.GetRecentAsync(sessionId, _options.HistoryLimit, ct);
        List<HistoryMessageDto> history = recent
            .Select(m => new HistoryMessageDto(m.Role, m.Content))
            .ToList();

        // 2. ai-service. On failure the client throws AiServiceUnavailableException (503),
        //    and nothing is saved: there is no answer to save (D-34)
        AiChatResultDto result = await _aiServiceClient.ChatAsync(history, message, requestId, ct);

        // 3. Save both messages, also when outcome is not "ok" (D-35).
        //    The assistant message is ReplyWithMarkers: valid markers only, for the next question
        var userMessage = new ChatMessage
        {
            SessionId = sessionId,
            Role = "user",
            Content = message,
            CreatedAt = receivedAt
        };
        var assistantMessage = new ChatMessage
        {
            SessionId = sessionId,
            Role = "assistant",
            Content = result.ReplyWithMarkers,
            CreatedAt = DateTime.UtcNow
        };
        await _historyRepository.AddAsync(userMessage, assistantMessage, ct);

        // 4. Cards from the database, by the ids only (D-15). Empty list when outcome is not "ok"
        List<ProductCardDto> products = await _cardBuilder.BuildAsync(result.ProductIds, ct);

        // The customer gets the clean text, without markers
        return new ChatResponseDto(result.Reply, products);
    }
}