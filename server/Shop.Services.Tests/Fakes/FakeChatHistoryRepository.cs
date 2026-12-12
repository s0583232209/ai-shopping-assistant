// היסטוריה מזויפת לבדיקות (D-78): רשימה בזיכרון במקום המסד.
// שומרת מה נשמר ומה התבקש, כדי שהבדיקה תוכל לבדוק בדיוק מה ChatService עשה.
// הסדר כאן הוא סדר ההוספה. הסדר לפי CreatedAt מול מסד אמיתי נבדק ב-Shop.Infrastructure.Tests.
using Shop.Domain.Entities;
using Shop.Services.Interfaces;

namespace Shop.Services.Tests.Fakes;

public class FakeChatHistoryRepository : IChatHistoryRepository
{
    // כל ההודעות ששמורות, מהישנה לחדשה. בדיקה יכולה למלא אותה מראש, כמו שיחה קודמת
    public List<ChatMessage> Messages { get; } = new();

    // ה-count האחרון שהתבקש ב-GetRecentAsync. null אם לא קראו לו
    public int? LastRequestedCount { get; private set; }

    // כמה פעמים נקרא AddAsync. בודקים איתו שב-503 לא נשמר דבר
    public int AddCallCount { get; private set; }

    public Task<List<ChatMessage>> GetRecentAsync(Guid sessionId, int count, CancellationToken ct)
    {
        LastRequestedCount = count;
        // ההודעות האחרונות של הסשן, מהישנה לחדשה, כמו שהחוזה מבטיח
        List<ChatMessage> sessionMessages = Messages.Where(m => m.SessionId == sessionId).ToList();
        List<ChatMessage> recent = sessionMessages.Skip(Math.Max(0, sessionMessages.Count - count)).ToList();
        return Task.FromResult(recent);
    }

    public Task AddAsync(ChatMessage userMessage, ChatMessage assistantMessage, CancellationToken ct)
    {
        AddCallCount++;
        Messages.Add(userMessage);
        Messages.Add(assistantMessage);
        return Task.CompletedTask;
    }
}
