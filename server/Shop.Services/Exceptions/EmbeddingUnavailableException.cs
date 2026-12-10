namespace Shop.Services.Exceptions;

public class EmbeddingUnavailableException : Exception
{
    // innerException keeps the original error (e.g. the timeout) for the log
    public EmbeddingUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}