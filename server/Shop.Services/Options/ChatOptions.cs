// הגדרות הצ'אט (SPEC §8): .NET ממלא אותן מההגדרות בעלייה, דרך IOptions (D-77).
// משתני הסביבה: Chat__HistoryLimit ו-Chat__MaxMessageLength. "__" מתורגם ל-":", כלומר הסעיף Chat והשדה.
namespace Shop.Services.Options;

public class ChatOptions
{
    // How many recent messages are sent to ai-service (D-17).
    // Even: messages are saved in pairs (question + answer), so the history always starts with a question
    public int HistoryLimit { get; set; } = 10;

    // Longest message allowed, counted after trimming spaces (D-20). Protects the LLM budget
    public int MaxMessageLength { get; set; } = 500;
}