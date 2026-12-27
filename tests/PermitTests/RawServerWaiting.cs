using System.Diagnostics;

namespace PermitTests;

/// <summary>
/// Not in <see cref="RawServer"/>, because TrimmedApp uses that one without xUnit.
/// </summary>
internal static class RawServerWaiting
{
    /// <summary>
    /// Waits until this many requests came. The test fails if a call ends before that, or if they
    /// don't come.
    /// </summary>
    public static async Task WaitForRequestsAsync(
        this RawServer server,
        int count,
        params IReadOnlyCollection<Task> calls
    )
    {
        var start = Stopwatch.GetTimestamp();
        while (server.Requests.Count < count)
        {
            if (calls.FirstOrDefault(call => call.IsCompleted) is { } ended)
            {
                await ended;
                Assert.Fail($"A call ended after {server.Requests.Count} of {count} requests.");
            }
            Assert.InRange(
                Stopwatch.GetElapsedTime(start),
                TimeSpan.Zero,
                TimeSpan.FromSeconds(20)
            );
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }
}
