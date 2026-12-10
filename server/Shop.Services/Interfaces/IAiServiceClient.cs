// הגבול מול ai-service (D-72): Services מכיר רק את הממשק, והמימוש עם HttpClient יושב ב-Infrastructure.
using Shop.Services.DTOs;

namespace Shop.Services.Interfaces;

public interface IAiServiceClient
{
    // Throws AiServiceUnavailableException on network error, timeout or 5xx (D-34)
    Task<AiChatResultDto> ChatAsync(List<HistoryMessageDto> history, string message,
                                    string requestId, CancellationToken ct);
}