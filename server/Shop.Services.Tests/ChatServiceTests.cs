// בדיקות ל-ChatService בגרסה הרזה של כרטיס 1.7ב: ולידציה, העברת requestId, ותקלה ב-ai-service.
using Shop.Services.Classes;
using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Tests.Fakes;

namespace Shop.Services.Tests;

public class ChatServiceTests
{
    private const string ValidSessionId = "8f1c2e3a-4b5d-4e6f-8a7b-9c0d1e2f3a4b";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-uuid")]
    public async Task HandleAsync_InvalidSessionId_ThrowsInvalidRequest(string? sessionId)
    {
        var client = new FakeAiServiceClient();
        var service = new ChatService(client);

        var ex = await Assert.ThrowsAsync<ChatValidationException>(() =>
            service.HandleAsync(new ChatRequestDto(sessionId, "שלום"), "req-1", CancellationToken.None));

        Assert.Equal("INVALID_REQUEST", ex.Error);
        Assert.Equal(ErrorMessages.InvalidRequest, ex.Message);
        Assert.Equal(0, client.CallCount);   // ai-service is not called
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task HandleAsync_EmptyMessage_ThrowsInvalidRequest(string? message)
    {
        var client = new FakeAiServiceClient();
        var service = new ChatService(client);

        var ex = await Assert.ThrowsAsync<ChatValidationException>(() =>
            service.HandleAsync(new ChatRequestDto(ValidSessionId, message), "req-1", CancellationToken.None));

        Assert.Equal("INVALID_REQUEST", ex.Error);
        Assert.Equal(0, client.CallCount);
    }

    [Fact]
    public async Task HandleAsync_Valid_PassesRequestIdAndTrimmedMessage()
    {
        var client = new FakeAiServiceClient();
        var service = new ChatService(client);

        await service.HandleAsync(new ChatRequestDto(ValidSessionId, "  נעלי ריצה  "), "req-abc", CancellationToken.None);

        Assert.Equal(1, client.CallCount);
        Assert.Equal("req-abc", client.LastRequestId);
        Assert.Equal("נעלי ריצה", client.LastMessage);
        Assert.Empty(client.LastHistory!);   // history arrives in card 2.4
    }

    [Fact]
    public async Task HandleAsync_Valid_ReturnsReplyWithEmptyProducts()
    {
        var client = new FakeAiServiceClient
        {
            Result = new AiChatResultDto("תשובה", "תשובה", new List<int>(), "ok")
        };
        var service = new ChatService(client);

        ChatResponseDto response = await service.HandleAsync(
            new ChatRequestDto(ValidSessionId, "שלום"), "req-1", CancellationToken.None);

        Assert.Equal("תשובה", response.Reply);
        Assert.Empty(response.Products);   // cards are built from card 2.4
    }

    [Fact]
    public async Task HandleAsync_AiServiceDown_ExceptionGoesUp()
    {
        var client = new FakeAiServiceClient
        {
            ExceptionToThrow = new AiServiceUnavailableException("ai-service returned 500")
        };
        var service = new ChatService(client);

        // ChatService does not catch it. GlobalExceptionHandler turns it into 503
        await Assert.ThrowsAsync<AiServiceUnavailableException>(() =>
            service.HandleAsync(new ChatRequestDto(ValidSessionId, "שלום"), "req-1", CancellationToken.None));
    }
}
