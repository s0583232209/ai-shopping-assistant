// הודעה אחת בשיחה. ההיסטוריה נשמרת במסד, כי ai-service לא שומר מצב (D-17).
// תשובת העוזר נשמרת עם הסימונים [P12] שעברו אימות, כדי ששאלת המשך תדע על איזה מוצר מדובר.
namespace Shop.Domain.Entities;

public class ChatMessage
{
    public long Id { get; set; }
    public Guid SessionId { get; set; }

    // אין משתמשים כרגע. השדה נשאר NULL, כהכנה לעתיד (D-18)
    public int? UserId { get; set; }

    // "user" או "assistant": אותם ערכים שעוברים ל-ai-service בחוזה (D-82)
    public string Role { get; set; } = "";

    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
