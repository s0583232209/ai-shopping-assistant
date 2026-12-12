// גבול מול המסד להיסטוריית השיחה (D-17, D-74). \u200FServices לא יודע איפה ההודעות נשמרות.
using Shop.Domain.Entities;

namespace Shop.Services.Interfaces;

public interface IChatHistoryRepository
{
    // The last `count` messages of the session, oldest first (the order the model reads them)
    Task<List<ChatMessage>> GetRecentAsync(Guid sessionId, int count, CancellationToken ct);

    // Saves the customer's message and the assistant's answer together, in one save (D-35)
    Task AddAsync(ChatMessage userMessage, ChatMessage assistantMessage, CancellationToken ct);
}