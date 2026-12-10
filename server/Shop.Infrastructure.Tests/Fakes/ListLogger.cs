// logger מזויף שאוסף כל שורת לוג כטקסט, כולל ההודעה של החריגה אם יש.
// בעזרתו בודקים שמפתח Cohere לא נרשם אף פעם (D-47).
using Microsoft.Extensions.Logging;

namespace Shop.Infrastructure.Tests.Fakes;

public class ListLogger<T> : ILogger<T>
{
    public List<string> Lines { get; } = new();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                            Func<TState, Exception?, string> formatter)
    {
        Lines.Add($"{logLevel}: {formatter(state, exception)} {exception}");
    }
}
