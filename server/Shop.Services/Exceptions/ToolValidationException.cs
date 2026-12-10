namespace Shop.Services.Exceptions;

public class ToolValidationException : Exception
{
    public string Error { get; }                     // INVALID_VALUE, MISSING_FIELD, ...
    public string? Field { get; }                    // "color"; null when not about one field
    public IReadOnlyList<string>? Allowed { get; }   // valid values, so the model can fix itself

    public ToolValidationException(string error, string message,
                                   string? field = null, IReadOnlyList<string>? allowed = null)
        : base(message)
    {
        Error = error;
        Field = field;
        Allowed = allowed;
    }
}