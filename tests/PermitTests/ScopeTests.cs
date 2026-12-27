using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

public sealed class ScopeTests : IDisposable
{
    private static readonly Scope Production = new()
    {
        Project = "main",
        Environment = "production",
    };

    private readonly CancellationTokenSource limit =
        CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

    /// <summary>
    /// A test that gets no scope fails after 30 seconds, and does not wait forever.
    /// </summary>
    public ScopeTests() => limit.CancelAfter(TimeSpan.FromSeconds(30));

    private CancellationToken Stop => limit.Token;

    public void Dispose() => limit.Dispose();

    [Fact]
    public async Task Twenty_first_calls_read_the_scope_once()
    {
        var reply = new TaskCompletionSource<Scope>();
        var reads = 0;
        var source = new ScopeSource(
            () =>
            {
                Interlocked.Increment(ref reads);
                return reply.Task;
            },
            TimeProvider.System
        );
        var calls = Enumerable
            .Range(0, 20)
            .Select(_ => Task.Run(() => source.GetAsync(Stop), Stop))
            .ToArray();
        reply.SetResult(Production);
        Assert.All(await Task.WhenAll(calls), scope => Assert.Same(Production, scope));
        Assert.Same(Production, await source.GetAsync(Stop));
        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task A_caller_that_cancels_leaves_the_scope_to_the_others()
    {
        var reply = new TaskCompletionSource<Scope>();
        var reads = 0;
        var source = new ScopeSource(
            () =>
            {
                reads++;
                return reply.Task;
            },
            TimeProvider.System
        );
        using var first = new CancellationTokenSource();
        var cancelled = source.GetAsync(first.Token);
        var others = Enumerable.Range(0, 19).Select(_ => source.GetAsync(Stop)).ToArray();

        await first.CancelAsync();

        Assert.True(cancelled.IsCanceled);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        Assert.Equal(first.Token, error.CancellationToken);
        Assert.All(others, call => Assert.False(call.IsCompleted));
        reply.SetResult(Production);
        Assert.All(await Task.WhenAll(others), scope => Assert.Same(Production, scope));
        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task A_failure_reaches_all_who_wait_and_is_not_kept()
    {
        var failed = new TaskCompletionSource<Scope>();
        var replies = new Queue<Task<Scope>>([failed.Task, Task.FromResult(Production)]);
        var source = new ScopeSource(replies.Dequeue, TimeProvider.System);
        Task<Scope>[] calls = [source.GetAsync(Stop), source.GetAsync(Stop)];
        failed.SetException(new IOException("failed"));
        foreach (var call in calls)
        {
            await Assert.ThrowsAsync<IOException>(() => call);
        }
        Assert.Same(Production, await source.GetAsync(Stop));
        Assert.Same(Production, await source.GetAsync(Stop));
    }

    [Fact]
    public async Task A_failure_before_the_request_is_not_kept()
    {
        var isFirst = true;
        var source = new ScopeSource(
            () =>
            {
                (var fails, isFirst) = (isFirst, false);
                return fails ? throw new IOException("failed") : Task.FromResult(Production);
            },
            TimeProvider.System
        );
        await Assert.ThrowsAsync<IOException>(() => source.GetAsync(Stop));
        Assert.Same(Production, await source.GetAsync(Stop));
    }

    [Fact]
    public async Task A_read_that_is_cancelled_is_not_kept()
    {
        var replies = new Queue<Task<Scope>>([
            Task.FromCanceled<Scope>(new CancellationToken(true)),
            Task.FromResult(Production),
        ]);
        var source = new ScopeSource(replies.Dequeue, TimeProvider.System);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.GetAsync(Stop));
        Assert.Same(Production, await source.GetAsync(Stop));
    }

    [Fact]
    public async Task A_read_without_a_result_gets_no_more_callers_after_five_seconds()
    {
        var time = new ManualTime();
        var replies = new List<TaskCompletionSource<Scope>>();
        var source = SourceOf(replies, time);
        var calls = new List<Task<Scope>>();
        foreach (var seconds in new[] { 0, 4.9, 5, 9.9, 10 })
        {
            time.Now = TimeSpan.FromSeconds(seconds);
            calls.Add(source.GetAsync(Stop));
        }
        Assert.Equal(3, replies.Count);

        replies[1].SetResult(Production);
        var scopes = await Task.WhenAll(calls);
        Assert.All(scopes, scope => Assert.Same(Production, scope));
        AssertKept(Production, source);

        replies[0].SetResult(new Scope());
        replies[2].SetException(new IOException("failed"));
        time.Now = TimeSpan.FromDays(1);
        AssertKept(Production, source);
        Assert.Equal(3, replies.Count);
    }

    /// <summary>An API that always needs longer than that must not delay every call.</summary>
    [Fact]
    public async Task A_late_success_ends_the_wait_for_a_younger_read()
    {
        var time = new ManualTime();
        var replies = new List<TaskCompletionSource<Scope>>();
        var source = SourceOf(replies, time);
        var first = source.GetAsync(Stop);
        time.Now = TimeSpan.FromSeconds(6);
        var second = source.GetAsync(Stop);
        replies[0].SetResult(Production);
        Assert.Same(Production, await first);
        Assert.Same(Production, await second);
        time.Now = TimeSpan.FromSeconds(12);
        AssertKept(Production, source);
        Assert.Equal(2, replies.Count);
    }

    [Fact]
    public async Task A_success_is_kept_as_soon_as_a_caller_can_see_it()
    {
        for (var round = 0; round < 1000; round++)
        {
            var time = new ManualTime();
            var replies = new List<TaskCompletionSource<Scope>>();
            var source = SourceOf(replies, time);
            var first = source.GetAsync(CancellationToken.None);
            time.Now = ScopeSource.LongestJoin;
            Assert.False(source.GetAsync(Stop).IsCompleted);
            var reply = Task.Run(() => replies[0].SetResult(Production), Stop);
            SpinWait.SpinUntil(() => first.IsCompleted || Stop.IsCancellationRequested);
            AssertKept(Production, source);
            await reply;
        }
    }

    [Fact]
    public async Task What_a_caller_does_with_the_scope_does_not_hold_up_others()
    {
        var reply = new TaskCompletionSource<Scope>();
        var source = new ScopeSource(() => reply.Task, TimeProvider.System);
        var othersGoOn = source
            .GetAsync(Stop)
            .ContinueWith(
                _ =>
                {
                    var other = new Thread(() => source.GetAsync(Stop)) { IsBackground = true };
                    other.Start();
                    return other.Join(TimeSpan.FromSeconds(20));
                },
                Stop,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default
            );
        reply.SetResult(Production);
        Assert.True(await othersGoOn);
    }

    [Fact]
    public async Task A_late_failure_ends_only_the_calls_that_wait_for_it()
    {
        var time = new ManualTime();
        var replies = new List<TaskCompletionSource<Scope>>();
        var source = SourceOf(replies, time);
        var first = source.GetAsync(Stop);
        time.Now = TimeSpan.FromSeconds(5);
        var second = source.GetAsync(Stop);
        replies[0].SetException(new IOException("failed"));
        await Assert.ThrowsAsync<IOException>(() => first);
        var third = source.GetAsync(Stop);
        Assert.Equal(2, replies.Count);
        replies[1].SetResult(Production);
        Assert.Same(Production, await second);
        Assert.Same(Production, await third);
    }

    [Fact]
    public async Task Many_threads_start_one_read_in_five_seconds()
    {
        const int Threads = 40;
        var time = new ManualTime();
        var reads = 0;
        var source = new ScopeSource(
            () =>
            {
                Interlocked.Increment(ref reads);
                return new TaskCompletionSource<Scope>().Task;
            },
            time
        );
        for (var round = 1; round <= 50; round++)
        {
            await RunAtOnceAsync(Threads, _ =>
            {
                Assert.False(source.GetAsync(Stop).IsCompleted);
                return Task.CompletedTask;
            });
            Assert.Equal(round, reads);
            time.Now += ScopeSource.LongestJoin;
        }
    }

    /// <summary>Two reads end while others call. Who got a scope then keeps getting one.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Many_threads_agree_on_the_first_success(bool firstFails, bool secondFails)
    {
        for (var round = 0; round < 100; round++)
        {
            var time = new ManualTime();
            TaskCompletionSource<Scope>[] replies = [new(), new()];
            var reads = 0;
            var source = new ScopeSource(
                () =>
                {
                    var read = Interlocked.Increment(ref reads);
                    return read <= 2 ? replies[read - 1].Task : Task.FromResult(new Scope());
                },
                time
            );
            var first = source.GetAsync(Stop);
            time.Now = ScopeSource.LongestJoin;
            var second = source.GetAsync(Stop);
            var kept = new ConcurrentBag<Scope>();
            await RunAtOnceAsync(8, async number =>
            {
                if (number < 2)
                {
                    End(replies[number], number == 0 ? firstFails : secondFails);
                    return;
                }
                while (await Record.ExceptionAsync(() => source.GetAsync(Stop)) is IOException) { }
                kept.Add(await source.GetAsync(Stop));
                kept.Add(await source.GetAsync(Stop));
            });
            foreach (var (call, mayFail) in new[] { (first, firstFails), (second, secondFails) })
            {
                var error = await Record.ExceptionAsync(() => call);
                Assert.True(error is null || (mayFail && error is IOException));
                if (error is null)
                {
                    kept.Add(await call);
                }
            }
            var before = reads;
            Assert.True(kept.TryPeek(out var one));
            Assert.All(kept, scope => Assert.Same(one, scope));
            AssertKept(one, source);
            Assert.Equal(before, reads);
        }

        static void End(TaskCompletionSource<Scope> reply, bool fails)
        {
            if (fails)
            {
                reply.SetException(new IOException("failed"));
            }
            else
            {
                reply.SetResult(new Scope());
            }
        }
    }

    /// <summary>An application can end itself when .NET reports such an exception.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_failure_that_nobody_waits_for_is_not_reported(bool isAfterSuccess)
    {
        const string Text = "a failure of the scope that nobody waits for";
        var reported = false;
        void Report(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            var error = e.Exception.ToString();
            // .NET refuses a second result for a task with an exception that lacks the text.
            var isSecondResult =
                e.Exception.InnerException is InvalidOperationException
                && error.Contains(nameof(ScopeSource), StringComparison.Ordinal);
            reported |= isSecondResult || error.Contains(Text, StringComparison.Ordinal);
        }
        TaskScheduler.UnobservedTaskException += Report;
        try
        {
            if (isAfterSuccess)
            {
                FailAfterSuccess(Text);
            }
            else
            {
                FailForNobody(Text);
            }
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= Report;
        }
        Assert.False(reported);
    }

    [Fact]
    public async Task A_given_scope_is_not_read()
    {
        Assert.Same(Production, await new ScopeSource(Production).GetAsync(Stop));
    }

    [Theory]
    [InlineData(null, null, "a project")]
    [InlineData("main", null, "an environment")]
    public void Says_what_a_call_needs(string? project, string? environment, string missing)
    {
        var scope = new Scope { Project = project, Environment = environment };
        var error = Assert.Throws<InvalidOperationException>(() => scope.Keys("Users.GetAsync"));
        Assert.Equal(
            $"Users.GetAsync needs {missing}, and neither the API key nor the client names one."
                + " Use WithScope to choose it.",
            error.Message
        );
        Assert.Equal(("main", "production"), Production.Keys("Users.GetAsync"));
    }

    /// <summary>Checks that a call gets a scope at once, without a wait for a read.</summary>
    private void AssertKept(Scope expected, ScopeSource source)
    {
        var call = source.GetAsync(Stop);
        Assert.True(call.IsCompletedSuccessfully);
        Assert.Same(expected, call.Result);
    }

    /// <summary>Returns a source whose reads end when the test ends the replies.</summary>
    private static ScopeSource SourceOf(
        List<TaskCompletionSource<Scope>> replies,
        TimeProvider time
    ) =>
        new(
            () =>
            {
                replies.Add(new TaskCompletionSource<Scope>());
                return replies[^1].Task;
            },
            time
        );

    /// <summary>Starts work on several threads at the same moment, and waits for all.</summary>
    private async Task RunAtOnceAsync(int threads, Func<int, Task> work)
    {
        using var ready = new Barrier(threads);
        var all = Enumerable
            .Range(0, threads)
            .Select(number =>
                Task.Factory.StartNew(
                        () =>
                        {
                            ready.SignalAndWait(Stop);
                            return work(number);
                        },
                        Stop,
                        TaskCreationOptions.LongRunning,
                        TaskScheduler.Default
                    )
                    .Unwrap()
            );
        await Task.WhenAll(all);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void FailForNobody(string text)
    {
        var reply = new TaskCompletionSource<Scope>();
        var source = new ScopeSource(() => reply.Task, TimeProvider.System);
        using var caller = new CancellationTokenSource();
        var call = source.GetAsync(caller.Token);
        caller.Cancel();
        Assert.True(call.IsCanceled);
        reply.SetException(new IOException(text));
        // This test stands in for the transport, whose task nobody but the source sees.
        _ = reply.Task.Exception;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void FailAfterSuccess(string text)
    {
        var time = new ManualTime();
        var replies = new List<TaskCompletionSource<Scope>>();
        var source = SourceOf(replies, time);
        _ = source.GetAsync(Stop);
        time.Now = ScopeSource.LongestJoin;
        _ = source.GetAsync(Stop);
        replies[1].SetResult(Production);
        AssertKept(Production, source);
        replies[0].SetException(new IOException(text));
        _ = replies[0].Task.Exception;
        AssertKept(Production, source);
    }
}
