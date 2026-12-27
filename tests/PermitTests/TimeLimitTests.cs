using System.Diagnostics;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

public class TimeLimitTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>Where a server can stop.</summary>
    public static TheoryData<string> Places =>
        ["reply", "body", "body of an error", "endless body", "next attempt"];

    /// <summary>The clock waits for the request, so a busy machine cannot break the test.</summary>
    [Theory]
    [MemberData(nameof(Places))]
    public async Task A_call_ends_at_its_limit(string place)
    {
        var time = new ManualTime();
        using var server = StopIn(place);
        using var transport = Calls.To(
            server,
            Calls.NoWaits with
            {
                ApiLimit = Limit,
                Time = time,
            }
        );
        var call = transport
            .SendAsync(Calls.Read)
            .WaitAsync(Patience, TestContext.Current.CancellationToken);
        if (place == "next attempt")
        {
            // The wait doesn't fit into the limit, so the call ends with the reply that it has.
            await Assert.ThrowsAsync<PermitRateLimitedException>(() => call);
            return;
        }
        await AssertWaitsAsync(server, call);
        time.EndTimers();
        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() => call);
        Assert.Contains(" within 500 ms.", error.Message, StringComparison.Ordinal);
        Assert.Equal([Limit], time.Timers);
        await AssertEndedAsync(server, place);
    }

    /// <summary>After such a wait, no time is left for another attempt.</summary>
    [Fact]
    public async Task A_wait_as_long_as_the_limit_ends_the_call_at_once()
    {
        var time = new ManualTime();
        var limit = TimeSpan.FromSeconds(10);
        using var server = new RawServer(RawServer.Status(429, "", "Retry-After: 10"));
        using var transport = Calls.To(
            server,
            Calls.NoWaits with
            {
                ApiLimit = limit,
                Time = time,
            }
        );
        await Assert.ThrowsAsync<PermitRateLimitedException>(() =>
            transport.SendAsync(Calls.Read).WaitAsync(TestContext.Current.CancellationToken)
        );
        Assert.Single(server.Requests);
        Assert.Equal([limit], time.Timers);
    }

    [Fact]
    public async Task The_limit_covers_all_attempts()
    {
        var time = new ManualTime();
        RawServer? server = null;
        server = new RawServer(
            RawServer.Status(503),
            RawServer.Status(503),
            (request, connection, stopped) => server!.Stall(request, connection, stopped)
        );
        using var stalled = server;
        using var transport = Calls.To(
            server,
            Calls.NoWaits with
            {
                ApiLimit = Limit,
                Time = time,
            }
        );
        var call = transport
            .SendAsync(Calls.Read)
            .WaitAsync(Patience, TestContext.Current.CancellationToken);
        await AssertWaitsAsync(server, call, requests: 3);
        time.EndTimers();
        await Assert.ThrowsAsync<PermitTimeoutException>(() => call);
        Assert.Equal([Limit], time.Timers);
    }

    [Fact]
    public async Task The_api_and_the_pdp_have_their_own_limits()
    {
        using var server = StopIn("reply");
        var settings = Calls.NoWaits with { PdpLimit = Limit };
        using var transport = Calls.To(server, settings);
        var start = Stopwatch.GetTimestamp();
        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() =>
            transport.SendAsync(Calls.Check)
        );
        Assert.InRange(Stopwatch.GetElapsedTime(start), Limit * 0.9, Patience);
        Assert.Contains(" within 500 ms.", error.Message, StringComparison.Ordinal);
        Assert.Equal(TimeSpan.FromSeconds(30), settings.ApiLimit);
        Assert.Equal(TimeSpan.FromSeconds(30), new TransportSettings().PdpLimit);
    }

    /// <summary>A process that stands still can come back after the whole time is over.</summary>
    [Theory]
    [InlineData(8, 7)]
    [InlineData(16, 0)]
    public async Task The_time_to_prepare_a_call_counts_also_when_the_server_waits(
        int prepared,
        int left
    )
    {
        var time = new ManualTime();
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(
            server,
            Calls.NoWaits with
            {
                ApiLimit = TimeSpan.FromSeconds(10),
                Time = time,
            }
        );
        var call = Calls.Read with { ServerWait = TimeSpan.FromSeconds(5) };
        await transport.SendAsync(
            call.Route,
            _ =>
            {
                time.Now = TimeSpan.FromSeconds(prepared);
                return ValueTask.FromResult(call);
            },
            TestContext.Current.CancellationToken
        );
        Assert.Equal([10, left], time.Timers.Select(timer => timer.TotalSeconds));
    }

    [Fact]
    public async Task A_server_that_accepts_no_connection_is_a_lost_connection()
    {
        using var server = new RawServer(RawServer.Status(200));
        var attempts = 0;
        using var transport = Calls.To(
            server,
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                {
                    Assert.Equal(TimeSpan.FromSeconds(10), handler.ConnectTimeout);
                    handler.ConnectTimeout = TimeSpan.FromMilliseconds(50);
                    handler.ConnectCallback = async (_, stop) =>
                    {
                        Interlocked.Increment(ref attempts);
                        await Task.Delay(Timeout.InfiniteTimeSpan, stop);
                        return Stream.Null;
                    };
                },
            }
        );
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.Contains("(TimeoutException: ", error.Message, StringComparison.Ordinal);
        Assert.Equal(4, attempts);
    }

    [Fact]
    public async Task A_cancelled_call_sends_nothing()
    {
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(server);
        var cancelled = new CancellationToken(true);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            transport.SendAsync(Calls.Read, cancelled)
        );
        Assert.Equal(cancelled, error.CancellationToken);
        Assert.Equal(0, server.Connections);
    }

    [Theory]
    [MemberData(nameof(Places))]
    public async Task The_caller_can_cancel_a_call_at_any_time(string place)
    {
        using var server = StopIn(place);
        using var transport = Calls.To(server);
        using var cancel = new CancellationTokenSource();
        var call = transport.SendAsync(Calls.Read, cancel.Token);
        await AssertWaitsAsync(server, call);
        await cancel.CancelAsync();
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
        Assert.Equal(cancel.Token, error.CancellationToken);
        await AssertEndedAsync(server, place);
    }

    [Theory]
    [MemberData(nameof(Places))]
    public async Task Disposing_the_client_ends_its_calls(string place)
    {
        using var server = StopIn(place);
        using var transport = Calls.To(server);
        var call = transport.SendAsync(Calls.Read);
        await AssertWaitsAsync(server, call);
        transport.Dispose();
        var error = await Assert.ThrowsAsync<ObjectDisposedException>(() => call);
        Assert.Equal("PermitSDK.Permit", error.ObjectName);
        await AssertEndedAsync(server, place);
    }

    /// <summary>
    /// .NET ends a read by closing its connection, and gives that as the cause. A reader of the log
    /// would look for a fault of the network.
    /// </summary>
    [Theory]
    [InlineData("limit", "reply")]
    [InlineData("limit", "body")]
    [InlineData("caller", "reply")]
    [InlineData("caller", "body")]
    [InlineData("client", "reply")]
    [InlineData("client", "body")]
    public async Task The_log_does_not_blame_the_network_for_a_call_that_was_ended(
        string end,
        string place
    )
    {
        var time = new ManualTime();
        using var server = StopIn(place);
        using var logs = new Logs();
        using var transport = Calls.To(
            server,
            Calls.NoWaits with
            {
                Time = time,
            },
            logs.CreateLogger("PermitSDK")
        );
        using var cancel = new CancellationTokenSource();
        var call = transport.SendAsync(Calls.Read, cancel.Token);
        await AssertWaitsAsync(server, call);
        switch (end)
        {
            case "limit":
                time.EndTimers();
                break;
            case "caller":
                await cancel.CancelAsync();
                break;
            default:
                transport.Dispose();
                break;
        }
        await Assert.ThrowsAnyAsync<Exception>(() =>
            call.WaitAsync(Patience, TestContext.Current.CancellationToken)
        );
        var line = Assert.Single(logs.Lines);
        Assert.Contains(": TaskCanceledException, attempt 1, ", line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_disposed_client_sends_nothing()
    {
        using var server = new RawServer(RawServer.Status(200));
        var transport = Calls.To(server);
        transport.Dispose();
        transport.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => transport.SendAsync(Calls.Read));
        Assert.Equal(0, server.Connections);
    }

    /// <summary>Returns a server that stops at a place where the call then waits.</summary>
    private static RawServer StopIn(string place)
    {
        RawServer? server = null;
        server = new RawServer(
            (request, connection, stopped) =>
                place switch
                {
                    "reply" => server!.Stall(request, connection, stopped),
                    "body" => server!.StallInBody(200)(request, connection, stopped),
                    "body of an error" => server!.StallInBody(404)(request, connection, stopped),
                    "endless body" => server!.Trickle(request, connection, stopped),
                    _ => RawServer.Status(429, "", "Retry-After: 20")(request, connection, stopped),
                }
        );
        return server;
    }

    private static async Task AssertWaitsAsync(RawServer server, Task call, int requests = 1)
    {
        await server.WaitForRequestsAsync(requests, call);
        await Task.Delay(200, TestContext.Current.CancellationToken);
        Assert.False(call.IsCompleted);
    }

    /// <summary>Checks that the call sent nothing more, and does not keep its connection.</summary>
    private static async Task AssertEndedAsync(RawServer server, string place)
    {
        if (place != "next attempt")
        {
            await AssertClosedByClientAsync(server);
        }
        Assert.Single(server.Requests);
    }

    private static async Task AssertClosedByClientAsync(RawServer server)
    {
        for (var wait = 0; wait < 500 && server.ClosedByClient == 0; wait++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
        Assert.Equal(1, server.ClosedByClient);
    }
}
