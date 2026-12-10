// ai-service לא זמין: רשת, timeout או 5xx. GlobalExceptionHandler מחזיר אותה כ-503 AI_UNAVAILABLE (D-34).
namespace Shop.Services.Exceptions;

public class AiServiceUnavailableException : Exception
{
    // innerException keeps the original error (e.g. the timeout) for the log
    public AiServiceUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}