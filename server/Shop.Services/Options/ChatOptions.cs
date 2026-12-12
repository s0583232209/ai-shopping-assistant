// הגדרות הצ'אט (SPEC §8): .NET ממלא אותן מההגדרות בעלייה, דרך IOptions (D-77).
// משתנה הסביבה: Chat__HistoryLimit. \u200F"__" מתורגם ל-":", כלומר הסעיף Chat והשדה HistoryLimit.
namespace Shop.Services.Options;

public class ChatOptions
{
    // How many recent messages are sent to ai-service (D-17).
    // Even: messages are saved in pairs (question + answer), so the history always starts with a question
    public int HistoryLimit { get; set; } = 10;
}