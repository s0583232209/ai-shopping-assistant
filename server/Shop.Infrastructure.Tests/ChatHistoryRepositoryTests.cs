// בדיקות אינטגרציה ל-ChatHistoryRepository מול Postgres אמיתי (D-78, D-99): ההודעות האחרונות, הסדר, והפרדה בין סשנים.
// כל בדיקה עם SessionId חדש, כי המסד משותף לכל הבדיקות במחלקה.
// לא רצות כברירת מחדל: dotnet test --filter "Category=Integration", עם TEST_CONNECTION_STRING.
using Shop.Domain.Entities;
using Shop.Infrastructure.Repositories;

namespace Shop.Infrastructure.Tests;

[Trait("Category", "Integration")]
[Collection(DatabaseCollection.Name)]
public class ChatHistoryRepositoryTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabaseFixture _fixture;

    public ChatHistoryRepositoryTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    // שומר שיחה של pairs זוגות שאלה-תשובה, דקה בין זוג לזוג, כמו ש-ChatService שומר: זוג בכל קריאה
    private async Task SaveConversationAsync(Guid sessionId, int pairs)
    {
        for (int i = 1; i <= pairs; i++)
        {
            await using var db = _fixture.CreateContext();
            var repository = new ChatHistoryRepository(db);
            DateTime askedAt = Start.AddMinutes(i);
            await repository.AddAsync(
                new ChatMessage { SessionId = sessionId, Role = "user", Content = $"Q{i}", CreatedAt = askedAt },
                new ChatMessage { SessionId = sessionId, Role = "assistant", Content = $"A{i}", CreatedAt = askedAt.AddSeconds(5) },
                CancellationToken.None);
        }
    }

    private async Task<List<string>> RecentContentsAsync(Guid sessionId, int count)
    {
        await using var db = _fixture.CreateContext();
        var repository = new ChatHistoryRepository(db);
        List<ChatMessage> messages = await repository.GetRecentAsync(sessionId, count, CancellationToken.None);
        return messages.Select(m => m.Content).ToList();
    }

    [Fact]
    public async Task GetRecentAsync_ReturnsTheLastMessages_OldestFirst()
    {
        var sessionId = Guid.NewGuid();
        await SaveConversationAsync(sessionId, pairs: 7);   // 14 messages

        List<string> contents = await RecentContentsAsync(sessionId, 10);

        // The last 10 of 14: Q1, A1, Q2, A2 are cut. Oldest first, each question before its answer
        Assert.Equal(new[] { "Q3", "A3", "Q4", "A4", "Q5", "A5", "Q6", "A6", "Q7", "A7" }, contents);
    }

    [Fact]
    public async Task GetRecentAsync_FewerThanCount_ReturnsAll()
    {
        var sessionId = Guid.NewGuid();
        await SaveConversationAsync(sessionId, pairs: 2);

        List<string> contents = await RecentContentsAsync(sessionId, 10);

        Assert.Equal(new[] { "Q1", "A1", "Q2", "A2" }, contents);
    }

    [Fact]
    public async Task GetRecentAsync_OtherSessionIsNotIncluded()
    {
        var mine = Guid.NewGuid();
        var other = Guid.NewGuid();
        await SaveConversationAsync(mine, pairs: 1);
        await SaveConversationAsync(other, pairs: 3);

        List<string> contents = await RecentContentsAsync(mine, 10);

        Assert.Equal(new[] { "Q1", "A1" }, contents);
    }

    [Fact]
    public async Task GetRecentAsync_NewSession_ReturnsEmpty()
    {
        List<string> contents = await RecentContentsAsync(Guid.NewGuid(), 10);

        Assert.Empty(contents);
    }

    [Fact]
    public async Task AddAsync_SavesAllFields()
    {
        var sessionId = Guid.NewGuid();
        await SaveConversationAsync(sessionId, pairs: 1);

        await using var db = _fixture.CreateContext();
        var repository = new ChatHistoryRepository(db);
        List<ChatMessage> messages = await repository.GetRecentAsync(sessionId, 10, CancellationToken.None);

        ChatMessage assistant = messages[1];
        Assert.True(assistant.Id > 0);   // the database gave it an id
        Assert.Equal(sessionId, assistant.SessionId);
        Assert.Equal("assistant", assistant.Role);
        Assert.Equal("A1", assistant.Content);
        Assert.Null(assistant.UserId);
        Assert.Equal(Start.AddMinutes(1).AddSeconds(5), assistant.CreatedAt);
    }
}
