using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace PermitTests;

/// <summary>Keeps each log line as text, with its category and level.</summary>
internal sealed class Logs : ILoggerFactory, ILogger
{
    private readonly ConcurrentQueue<string> lines = [];
    private string category = "";

    public IReadOnlyList<string> Lines => [.. lines];

    public ILogger CreateLogger(string categoryName)
    {
        category = categoryName;
        return this;
    }

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    ) => lines.Enqueue($"{category} {logLevel}: {formatter(state, exception)}{exception}");

    public bool IsEnabled(LogLevel logLevel) => true;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public void AddProvider(ILoggerProvider provider) { }

    public void Dispose() { }
}
