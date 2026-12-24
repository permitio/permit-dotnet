using System.Collections.Concurrent;
using System.Reflection;
using Xunit.v3;

namespace PermitLiveTests;

/// <summary>
/// Cancels a test after some minutes, so that it fails with its name and the place where it waits.
/// A test that ignores the token of its context ends the whole run after the same time again. The
/// option <c>--timeout</c> of the test runner also ends a run, but names no test.
/// <c>PermitTests</c> uses this too. The file is here because <c>scripts/live-tests.sh</c> copies
/// this folder.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class TestTimeLimitAttribute(int minutes) : BeforeAfterTestAttribute
{
    private readonly TimeSpan limit = TimeSpan.FromMinutes(minutes);

    private readonly ConcurrentDictionary<string, Timer> timers = new();

    public override void Before(MethodInfo methodUnderTest, IXunitTest test)
    {
        var context = TestContext.Current;
        var isCancelled = false;
        timers[test.UniqueID] = new Timer(
            _ =>
            {
                if (isCancelled)
                {
                    Console.Error.WriteLine($"This test does not end: {test.TestDisplayName}");
                    Environment.Exit(1);
                }
                isCancelled = true;
                context.CancelCurrentTest();
            },
            null,
            limit,
            limit
        );
    }

    public override void After(MethodInfo methodUnderTest, IXunitTest test)
    {
        if (timers.TryRemove(test.UniqueID, out var timer))
        {
            timer.Dispose();
        }
    }
}
