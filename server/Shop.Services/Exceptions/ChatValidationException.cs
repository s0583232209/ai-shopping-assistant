// בקשת צ'אט לא תקינה. GlobalExceptionHandler מחזיר אותה כ-400 (D-73).
namespace Shop.Services.Exceptions;

public class ChatValidationException : Exception
{
    public string Error { get; }   // INVALID_REQUEST or MESSAGE_TOO_LONG
    public ChatValidationException(string error, string message) : base(message)
    {
        Error = error;
    }
}