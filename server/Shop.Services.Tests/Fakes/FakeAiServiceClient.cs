// מחליף את ai-service בבדיקות: רושם מה נשלח אליו, ומחזיר תשובה קבועה או זורק חריגה.
using Shop.Services.DTOs;
using Shop.Services.Interfaces;

namespace Shop.Services.Tests.Fakes;

public class FakeAiServiceClient : IAiServiceClient
{
    // What the last call received, so a test can check what ChatService sent
    public int CallCount { get; private set; }
    public List<HistoryMessageDto>? LastHistory { get; private set; }
    public string? LastMessage { get; private set; }
    public string? LastRequestId { get; private set; }

    // The answer to return. A test can replace it
    public AiChatResultDto Result { get; set; } =
        new AiChatResultDto("fixed reply", "fixed reply", new List<int>(), "ok");

    // When set, ChatAsync throws it instead of answering (simulates ai-service down)
    public Exception? ExceptionToThrow { get; set; }

    public Task<AiChatResultDto> ChatAsync(List<HistoryMessageDto> history, string message,
                                           string requestId, CancellationToken ct)
    {
        CallCount++;
        LastHistory = history;
        LastMessage = message;
        LastRequestId = requestId;

        if (ExceptionToThrow != null)
        {
            throw ExceptionToThrow;
        }

        return Task.FromResult(Result);
    }
}
