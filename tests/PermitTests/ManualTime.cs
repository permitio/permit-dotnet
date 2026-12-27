using System.Collections.Concurrent;

namespace PermitTests;

/// <summary>
/// A clock that the test sets. It keeps how long each timer is set for. No timer ends by itself.
/// </summary>
internal sealed class ManualTime : TimeProvider
{
    private readonly ConcurrentQueue<TimeSpan> timers = [];
    private readonly ConcurrentQueue<Action> ends = [];

    public TimeSpan Now { get; set; }

    public IReadOnlyList<TimeSpan> Timers => [.. timers];

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => Now.Ticks;

    /// <summary>Ends all timers that were started, whatever they are set for.</summary>
    public void EndTimers()
    {
        while (ends.TryDequeue(out var end))
        {
            end();
        }
    }

    public override ITimer CreateTimer(
        TimerCallback callback,
        object? state,
        TimeSpan dueTime,
        TimeSpan period
    )
    {
        timers.Enqueue(dueTime);
        ends.Enqueue(() => callback(state));
        return new ManualTimer(timers);
    }

    private sealed class ManualTimer(ConcurrentQueue<TimeSpan> timers) : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            timers.Enqueue(dueTime);
            return true;
        }

        public void Dispose() { }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
