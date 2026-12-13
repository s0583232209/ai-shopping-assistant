// בדיקות ל-ChatService (SPEC §4.4): ולידציה, היסטוריה, שמירה גם כש-outcome אינו ok (D-35),
// אין שמירה כש-ai-service לא זמין (D-34), וכרטיסים לפי ה-ids בלבד (D-15).
using Shop.Domain.Entities;
using Shop.Services.Classes;
using Shop.Services.DTOs;
using Shop.Services.Exceptions;
using Shop.Services.Options;
using Shop.Services.Tests.Fakes;

namespace Shop.Services.Tests;

public class ChatServiceTests
{
    private const string ValidSessionId = "8f1c2e3a-4b5d-4e6f-8a7b-9c0d1e2f3a4b";
    private static readonly Guid SessionGuid = Guid.Parse(ValidSessionId);

    private readonly FakeAiServiceClient _client = new();
    private readonly FakeChatHistoryRepository _history = new();

    // בונה ChatService כמו ש-DI בונה אותו, עם fakes. ‏ProductCardBuilder אמיתי, מעל קטלוג מזויף.
    // Microsoft.Extensions.Options.Options נכתב במלואו: בתוך Shop.Services.Tests, השם Options לבד
    // מתפרש כ-namespace ‏Shop.Services.Options
    private ChatService CreateService(int historyLimit = 10, int maxMessageLength = 500)
    {
        CatalogLookups lookups = LookupTestData.Create();
        var catalog = new FakeCatalogRepository(lookups, new List<Product> { ProductTestData.CreateShirt(lookups) });
        var cardBuilder = new ProductCardBuilder(catalog, new FakePriceCalculator(), new ImageSelector());
        var options = Microsoft.Extensions.Options.Options.Create(
            new ChatOptions { HistoryLimit = historyLimit, MaxMessageLength = maxMessageLength });
        return new ChatService(_client, _history, cardBuilder, options);
    }

    private static ChatMessage Message(string role, string content, Guid? sessionId = null) => new()
    {
        SessionId = sessionId ?? SessionGuid,
        Role = role,
        Content = content
    };

    private Task<ChatResponseDto> SendAsync(string message) =>
        CreateService().HandleAsync(new ChatRequestDto(ValidSessionId, message), "req-1", CancellationToken.None);

    // ---------- ולידציה ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-uuid")]
    public async Task HandleAsync_InvalidSessionId_ThrowsInvalidRequest(string? sessionId)
    {
        var ex = await Assert.ThrowsAsync<ChatValidationException>(() =>
            CreateService().HandleAsync(new ChatRequestDto(sessionId, "שלום"), "req-1", CancellationToken.None));

        Assert.Equal("INVALID_REQUEST", ex.Error);
        Assert.Equal(ErrorMessages.InvalidRequest, ex.Message);
        Assert.Equal(0, _client.CallCount);      // ai-service is not called
        Assert.Equal(0, _history.AddCallCount);  // nothing is saved
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task HandleAsync_EmptyMessage_ThrowsInvalidRequest(string? message)
    {
        var ex = await Assert.ThrowsAsync<ChatValidationException>(() =>
            CreateService().HandleAsync(new ChatRequestDto(ValidSessionId, message), "req-1", CancellationToken.None));

        Assert.Equal("INVALID_REQUEST", ex.Error);
        Assert.Equal(0, _client.CallCount);
        Assert.Equal(0, _history.AddCallCount);
    }

    // ---------- אורך ההודעה (D-20, כרטיס 3.2) ----------
    // האורך נבדק אחרי חיתוך הרווחים, ולכן רווחים מסביב לא נספרים

    [Fact]
    public async Task HandleAsync_MessageAtMaxLength_IsAccepted()
    {
        string message = new string('א', 500);

        await SendAsync(message);

        Assert.Equal(1, _client.CallCount);
        Assert.Equal(message, _client.LastMessage);
    }

    [Fact]
    public async Task HandleAsync_MessageOverMaxLength_ThrowsMessageTooLong()
    {
        var ex = await Assert.ThrowsAsync<ChatValidationException>(() => SendAsync(new string('א', 501)));

        Assert.Equal("MESSAGE_TOO_LONG", ex.Error);
        Assert.Equal(ErrorMessages.MessageTooLong, ex.Message);
        Assert.Equal(0, _client.CallCount);      // ai-service is not called
        Assert.Equal(0, _history.AddCallCount);  // nothing is saved
    }

    [Fact]
    public async Task HandleAsync_MaxLengthWithSurroundingSpaces_IsAcceptedAndTrimmed()
    {
        string message = new string('א', 500);

        await SendAsync("   " + message + "   ");

        Assert.Equal(1, _client.CallCount);
        Assert.Equal(message, _client.LastMessage);
    }

    [Fact]
    public async Task HandleAsync_OverMaxLengthWithSurroundingSpaces_ThrowsMessageTooLong()
    {
        var ex = await Assert.ThrowsAsync<ChatValidationException>(() =>
            SendAsync("   " + new string('א', 501) + "   "));

        Assert.Equal("MESSAGE_TOO_LONG", ex.Error);
        Assert.Equal(0, _client.CallCount);
    }

    [Fact]
    public async Task HandleAsync_UsesMaxMessageLengthFromOptions()
    {
        // המגבלה מגיעה מההגדרות (Chat__MaxMessageLength), ולא כתובה בקוד
        var ex = await Assert.ThrowsAsync<ChatValidationException>(() =>
            CreateService(maxMessageLength: 10).HandleAsync(
                new ChatRequestDto(ValidSessionId, new string('א', 11)), "req-1", CancellationToken.None));

        Assert.Equal("MESSAGE_TOO_LONG", ex.Error);
    }

    [Fact]
    public async Task HandleAsync_Valid_PassesRequestIdAndTrimmedMessage()
    {
        await CreateService().HandleAsync(new ChatRequestDto(ValidSessionId, "  נעלי ריצה  "), "req-abc",
            CancellationToken.None);

        Assert.Equal(1, _client.CallCount);
        Assert.Equal("req-abc", _client.LastRequestId);
        Assert.Equal("נעלי ריצה", _client.LastMessage);
    }

    // ---------- היסטוריה (D-17) ----------

    [Fact]
    public async Task HandleAsync_SendsHistoryOldestFirst_WithMarkers()
    {
        _history.Messages.Add(Message("user", "נעלי ספורט"));
        _history.Messages.Add(Message("assistant", "יש את Cloud Runner [P12]."));

        await SendAsync("יש את זה בכחול?");

        Assert.Equal(new[]
        {
            new HistoryMessageDto("user", "נעלי ספורט"),
            new HistoryMessageDto("assistant", "יש את Cloud Runner [P12]."),   // the marker goes to ai-service
        }, _client.LastHistory);
    }

    [Fact]
    public async Task HandleAsync_AsksForHistoryLimitMessages()
    {
        await CreateService(historyLimit: 4).HandleAsync(new ChatRequestDto(ValidSessionId, "שלום"), "req-1",
            CancellationToken.None);

        Assert.Equal(4, _history.LastRequestedCount);
    }

    [Fact]
    public async Task HandleAsync_NewMessageIsNotInTheHistorySent()
    {
        // ההודעה החדשה עוברת ב-message, ולא גם בהיסטוריה: ההיסטוריה נשלפת לפני השמירה
        await SendAsync("שאלה ראשונה");

        Assert.Empty(_client.LastHistory!);
    }

    [Fact]
    public async Task HandleAsync_OtherSessionIsNotSent()
    {
        _history.Messages.Add(Message("user", "שיחה של מישהו אחר", Guid.NewGuid()));

        await SendAsync("שלום");

        Assert.Empty(_client.LastHistory!);
    }

    // ---------- שמירה (D-35) ----------

    [Fact]
    public async Task HandleAsync_SavesUserMessageAndReplyWithMarkers()
    {
        _client.Result = new AiChatResultDto("Cloud Runner.", "Cloud Runner [P10].",
            new List<int> { ProductTestData.ShirtId }, "ok");

        await SendAsync("  נעלי ריצה  ");

        Assert.Equal(1, _history.AddCallCount);
        ChatMessage user = _history.Messages[0];
        ChatMessage assistant = _history.Messages[1];

        Assert.Equal(SessionGuid, user.SessionId);
        Assert.Equal("user", user.Role);
        Assert.Equal("נעלי ריצה", user.Content);   // trimmed, as sent to ai-service
        Assert.Null(user.UserId);                    // no users yet (D-18)

        Assert.Equal(SessionGuid, assistant.SessionId);
        Assert.Equal("assistant", assistant.Role);
        Assert.Equal("Cloud Runner [P10].", assistant.Content);   // with markers, not the clean reply

        // The answer is created after the question, so it sorts after it in the database
        Assert.True(user.CreatedAt <= assistant.CreatedAt);
    }

    [Theory]
    [InlineData("tool_failure")]
    [InlineData("limit_reached")]
    [InlineData("llm_incomplete")]
    public async Task HandleAsync_OutcomeNotOk_StillSavesBothMessages(string outcome)
    {
        const string fixedText = "לא הצלחתי לבדוק את המלאי כרגע, נסו שוב מאוחר יותר.";
        _client.Result = new AiChatResultDto(fixedText, fixedText, new List<int>(), outcome);

        ChatResponseDto response = await SendAsync("נעלי ריצה");

        // The customer saw the fixed message, so the history holds it too (D-35)
        Assert.Equal(1, _history.AddCallCount);
        Assert.Equal("נעלי ריצה", _history.Messages[0].Content);
        Assert.Equal(fixedText, _history.Messages[1].Content);
        Assert.Equal(fixedText, response.Reply);
        Assert.Empty(response.Products);
    }

    [Fact]
    public async Task HandleAsync_AiServiceDown_ExceptionGoesUpAndNothingIsSaved()
    {
        _client.ExceptionToThrow = new AiServiceUnavailableException("ai-service returned 500");

        // ChatService does not catch it. GlobalExceptionHandler turns it into 503
        await Assert.ThrowsAsync<AiServiceUnavailableException>(() => SendAsync("שלום"));

        Assert.Equal(0, _history.AddCallCount);   // no answer, nothing to save (D-34)
    }

    // ---------- כרטיסים (D-15) ----------

    [Fact]
    public async Task HandleAsync_ReturnsCleanReplyAndCardsFromTheDatabase()
    {
        const int missingId = 999;
        _client.Result = new AiChatResultDto("חולצה בסיסית.", "חולצה בסיסית [P10].",
            new List<int> { ProductTestData.ShirtId, missingId }, "ok");

        ChatResponseDto response = await SendAsync("חולצה");

        Assert.Equal("חולצה בסיסית.", response.Reply);   // the customer never sees markers
        ProductCardDto card = Assert.Single(response.Products);   // 999 is not in the database: no card
        Assert.Equal(ProductTestData.ShirtId, card.ProductId);
        Assert.Equal("חולצה בסיסית", card.Name);            // name from the database, not from ai-service
        Assert.Equal(80 + FakePriceCalculator.Markup, card.Price);   // price through IPriceCalculator (D-06)
    }

    [Fact]
    public async Task HandleAsync_NoProductIds_ReturnsNoCards()
    {
        _client.Result = new AiChatResultDto("שלום!", "שלום!", new List<int>(), "ok");

        ChatResponseDto response = await SendAsync("היי");

        Assert.Equal("שלום!", response.Reply);
        Assert.Empty(response.Products);
    }
}
