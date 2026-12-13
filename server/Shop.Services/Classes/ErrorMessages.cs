// הנוסחים הקבועים בעברית שה-server מחזיר ל-client (SPEC §7, D-109). מקום אחד לכל הנוסחים.
namespace Shop.Services.Classes;

public static class ErrorMessages
{
    public const string InvalidRequest = "הבקשה לא תקינה.";
    public const string AiUnavailable = "העוזר לא זמין כרגע. נסו שוב בעוד רגע.";
    public const string RateLimited = "נשלחו הרבה הודעות בזמן קצר. נסו שוב בעוד דקה.";
    public const string MessageTooLong = "ההודעה ארוכה מדי (עד 500 תווים).";
}