using System.Runtime.CompilerServices;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>Transports that share the connections of another one.</summary>
public class ViewTests
{
    [Fact]
    public async Task A_view_uses_the_connections_of_its_origin_and_leaves_them_open()
    {
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(server);
        await transport.SendAsync(Calls.Read);
        var view = transport.Share(null);
        await view.SendAsync(Calls.Read);
        view.Dispose();
        view.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => view.SendAsync(Calls.Read));
        await transport.SendAsync(Calls.Read);
        Assert.Equal((3, 1), (server.Requests.Count, server.Connections));
    }

    [Fact]
    public async Task A_view_can_have_its_own_limit()
    {
        RawServer? server = null;
        server = new RawServer((request, stream, stop) => server!.Stall(request, stream, stop));
        using var stalled = server;
        using var transport = Calls.To(
            server,
            Calls.NoWaits with
            {
                ApiLimit = TimeSpan.FromMilliseconds(200),
                PdpLimit = TimeSpan.FromMilliseconds(300),
            }
        );
        using var same = transport.Share(null);
        using var other = transport.Share(TimeSpan.FromMilliseconds(400));
        await AssertLimitAsync(same, Calls.Read, 200);
        await AssertLimitAsync(same, Calls.Check, 300);
        await AssertLimitAsync(other, Calls.Read, 400);
        await AssertLimitAsync(other, Calls.Check, 400);
        await AssertLimitAsync(transport, Calls.Read, 200);
    }

    [Theory]
    [InlineData(0, true, true, true)]
    [InlineData(1, false, true, true)]
    [InlineData(2, false, false, true)]
    public async Task Disposing_a_transport_ends_its_calls_and_those_of_its_views(
        int disposed,
        params bool[] ends
    )
    {
        var release = new TaskCompletionSource();
        using var server = new RawServer(
            async (request, connection, stopped) =>
            {
                await release.Task.WaitAsync(stopped);
                await RawServer.Status(200)(request, connection, stopped);
            }
        );
        using var origin = Calls.To(server);
        using var view = origin.Share(null);
        using var viewOfView = view.Share(TimeSpan.FromSeconds(60));
        Transport[] transports = [origin, view, viewOfView];
        var calls = transports.Select(transport => transport.SendAsync(Calls.Read)).ToList();
        await server.WaitForRequestsAsync(calls.Count, calls);

        transports[disposed].Dispose();
        foreach (var (call, isEnded) in calls.Zip(ends))
        {
            if (isEnded)
            {
                await Assert.ThrowsAsync<ObjectDisposedException>(() => call);
            }
        }
        release.SetResult();
        foreach (var (call, isEnded) in calls.Zip(ends))
        {
            Assert.True(isEnded || (await call).StatusCode == 200);
        }
        foreach (var (transport, isEnded) in transports.Zip(ends))
        {
            var error = await Record.ExceptionAsync(() => transport.SendAsync(Calls.Read));
            Assert.Equal(isEnded, error is ObjectDisposedException);
        }
    }

    [Fact]
    public async Task A_view_that_nobody_disposes_does_not_stay_in_memory()
    {
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(server);
        var view = await UseViewAsync(transport);
        for (var i = 0; i < 50 && view.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
        Assert.False(view.IsAlive);
        await transport.SendAsync(Calls.Read);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WeakReference> UseViewAsync(Transport transport)
    {
        var view = transport.Share(null);
        await view.SendAsync(Calls.Read);
        return new WeakReference(view);
    }

    private static async Task AssertLimitAsync(Transport transport, Call call, int milliseconds)
    {
        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() =>
            transport.SendAsync(call)
        );
        Assert.Contains($" within {milliseconds} ms.", error.Message, StringComparison.Ordinal);
    }
}
