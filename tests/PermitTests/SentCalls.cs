using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace PermitTests;

/// <summary>
/// Counts what the clients of the tests really sent. The transport logs each reply, and this keeps
/// the operations of those that say that the call worked.
/// </summary>
internal sealed class SentCalls : ILoggerFactory, ILogger
{
    private readonly ConcurrentDictionary<string, int> ofThisClient = new();

    /// <summary>
    /// For each operation, how often the client that sent it most got a good reply.
    /// </summary>
    public static ConcurrentDictionary<string, int> MostOfOneClient { get; } = new();

    public ILogger CreateLogger(string categoryName) => this;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    )
    {
        var values = (state as IEnumerable<KeyValuePair<string, object?>> ?? []).ToDictionary();
        if (
            values.GetValueOrDefault("Operation") is string operation
            && values.GetValueOrDefault("Status") is >= 200 and < 300
        )
        {
            var count = ofThisClient.AddOrUpdate(operation, 1, (_, known) => known + 1);
            MostOfOneClient.AddOrUpdate(operation, count, (_, most) => Math.Max(most, count));
        }
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public void AddProvider(ILoggerProvider provider) { }

    public void Dispose() { }
}
