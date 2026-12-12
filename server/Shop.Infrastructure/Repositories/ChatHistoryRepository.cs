// מימוש ההיסטוריה מול המסד, בטבלה ChatMessages (D-17).
// הסדר נקבע לפי CreatedAt: הודעת המשתמש נוצרת לפני הקריאה ל-ai-service, ותשובת העוזר אחריה.
using Microsoft.EntityFrameworkCore;
using Shop.Domain.Entities;
using Shop.Infrastructure.Data;
using Shop.Services.Interfaces;

namespace Shop.Infrastructure.Repositories;

public class ChatHistoryRepository : IChatHistoryRepository
{
    private readonly AppDbContext _db;

    public ChatHistoryRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ChatMessage>> GetRecentAsync(Guid sessionId, int count, CancellationToken ct)
    {
        // Newest first, so Take(count) keeps the LAST messages. Id breaks ties
        List<ChatMessage> newestFirst = await _db.ChatMessages
            .AsNoTracking()
            .Where(m => m.SessionId == sessionId)
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Take(count)
            .ToListAsync(ct);

        // Back to oldest first, the order the model reads a conversation
        newestFirst.Reverse();
        return newestFirst;
    }

    public async Task AddAsync(ChatMessage userMessage, ChatMessage assistantMessage, CancellationToken ct)
    {
        _db.ChatMessages.Add(userMessage);
        _db.ChatMessages.Add(assistantMessage);

        // One SaveChanges = one transaction: both messages are saved, or none
        await _db.SaveChangesAsync(ct);
    }
}