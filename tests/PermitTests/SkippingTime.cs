using System.Collections.Concurrent;

namespace PermitTests;

/// <summary>A clock that jumps over the waits between attempts, and keeps their lengths.</summary>
/// <param name="limit">The time limit of a call, whose timer must not jump.</param>
internal sealed class SkippingTime(TimeSpan limit) : TimeProvider
{
    private readonly ConcurrentQueue<TimeSpan> waits = [];

    public IReadOnlyList<TimeSpan> Waits => [.. waits];

    public override long GetTimestamp() =>
        base.GetTimestamp() + (long)(waits.Sum(wait => wait.TotalSeconds) * TimestampFrequency);

    public override ITimer CreateTimer(
        TimerCallback callback,
        object? state,
        TimeSpan dueTime,
        TimeSpan period
    )
    {
        if (dueTime == limit)
        {
            return base.CreateTimer(callback, state, dueTime, period);
        }
        waits.Enqueue(dueTime);
        return base.CreateTimer(callback, state, TimeSpan.Zero, period);
    }
}
