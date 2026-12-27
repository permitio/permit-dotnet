using System.Text.Json;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>What a service can give a call, apart from its keys and its body.</summary>
public class CallTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(500);

    [Fact]
    public async Task A_call_has_its_own_headers_and_token()
    {
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(server);
        await transport.SendAsync(
            Calls.Check with
            {
                Headers = new Dictionary<string, string> { ["X-Tenant-ID"] = "tenant-1" },
                Token = new ApiKey("elements-token", "elementsToken"),
            }
        );
        await transport.SendAsync(Calls.Check);
        Assert.Equal(
            [("tenant-1", "Bearer elements-token"), (null, "Bearer synthetic-key")],
            server.Requests.Select(request =>
                (request.Header("X-Tenant-ID"), request.Header("Authorization"))
            )
        );
    }

    [Theory]
    [InlineData("pw", "pw")]
    [InlineData("a \"b\"\nc", "a \"b\"\nc")]
    [InlineData("a \"b\"\nc", "a \"b\" c")]
    [InlineData("a \"b\"\nc", "a%20%22b%22%0ac")]
    [InlineData("a \"b\"\nc", "a \\\"b\\\"\\nc")]
    [InlineData(" Basic pw", "pw")]
    [InlineData("half \ud800 pair", "half")]
    public async Task A_secret_of_a_call_is_in_none_of_its_exceptions(string secret, string sent)
    {
        var detail = JsonSerializer.Serialize($"Not good: {sent}, at all");
        var body = $$$"""{"message": {{{detail}}}, "additional_info": {"a": [{{{detail}}}]}}""";
        using var server = new RawServer(RawServer.Status(422, body), RawServer.Status(200, "{}"));
        using var transport = Calls.To(server);
        var call = Calls.Check with { Secrets = [null, " ", secret] };

        var error = await Assert.ThrowsAsync<PermitValidationException>(() =>
            transport.SendAsync(call)
        );
        var info = Assert.NotNull(error.AdditionalInfo).ToString();
        if (sent == "half")
        {
            // JSON cannot hold this secret, so no server got it.
            Assert.Contains("Not good: half, at all", error.Message, StringComparison.Ordinal);
            return;
        }
        Assert.Contains("Not good: [REDACTED], at all", error.Message, StringComparison.Ordinal);
        Assert.Equal("""{"a":["Not good: [REDACTED], at all"]}""", info);

        var reply = await transport.SendAsync(call);
        var unexpected = Assert.Throws<PermitUnexpectedResponseException>(() =>
            reply.Read<int>(_ => throw new JsonException($"no {sent}, at all"))
        );
        Assert.EndsWith(": no [REDACTED], at all", unexpected.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_lost_connection_does_not_show_the_secrets_of_the_call()
    {
        using var transport = Calls.To(
            new Uri("http://permit.example.com"),
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                {
                    handler.UseProxy = false;
                    handler.ConnectCallback = (_, _) => throw new IOException("no pw, no token-1");
                },
            }
        );
        var call = Calls.Check with { Secrets = ["pw"], Token = new ApiKey("token-1") };
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(call)
        );
        Assert.Contains("no [REDACTED], no [REDACTED]", error.Message, StringComparison.Ordinal);
        Assert.Null(error.InnerException);
    }

    [Fact]
    public async Task An_ordinary_text_is_hidden_only_if_it_is_long()
    {
        const string Body = """{"message": "1 of 1: x-header-1, 8-letter, 7-chars"}""";
        using var server = new RawServer(RawServer.Status(400, Body));
        using var transport = Calls.To(server);
        var error = await Assert.ThrowsAsync<PermitApiException>(() =>
            transport.SendAsync(
                Calls.Check with
                {
                    PossibleSecrets =
                    [
                        null,
                        "",
                        "1",
                        "x-header-1",
                        "Bearer 8-letter",
                        "token 7-chars",
                    ],
                }
            )
        );
        Assert.Equal("1 of 1: [REDACTED], [REDACTED], 7-chars", error.Detail);
    }

    [Fact]
    public async Task The_api_key_and_a_secret_inside_another_one_are_hidden_too()
    {
        const string Body = """{"message": "synthetic-key, user:pw and user"}""";
        using var server = new RawServer(RawServer.Status(400, Body));
        using var transport = Calls.To(server);
        var error = await Assert.ThrowsAsync<PermitApiException>(() =>
            transport.SendAsync(Calls.Check with { Secrets = ["user", "user:pw"] })
        );
        Assert.Equal("[REDACTED], [REDACTED] and [REDACTED]", error.Detail);
    }

    [Fact]
    public async Task The_secrets_of_a_call_stay_with_it()
    {
        using var server = new RawServer(RawServer.Status(400, """{"message": "no pw"}"""));
        using var transport = Calls.To(server);
        foreach (var (secret, detail) in new[] { ("pw", "no [REDACTED]"), (null, "no pw") })
        {
            var error = await Assert.ThrowsAsync<PermitApiException>(() =>
                transport.SendAsync(Calls.Check with { Secrets = [secret] })
            );
            Assert.Equal(detail, error.Detail);
        }
    }

    [Fact]
    public async Task The_wait_of_the_server_comes_on_top_of_the_limit()
    {
        using var server = new RawServer(
            async (request, connection, stopped) =>
            {
                await Task.Delay(Limit * 2, stopped);
                await RawServer.Status(200)(request, connection, stopped);
            }
        );
        using var transport = Calls.To(server, Calls.NoWaits with { PdpLimit = Limit });
        var call = Calls.Check with { ServerWait = TimeSpan.FromSeconds(30) };
        Assert.Equal(200, (await transport.SendAsync(call)).StatusCode);

        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() =>
            transport.SendAsync(call with { ServerWait = TimeSpan.FromMilliseconds(100) })
        );
        Assert.Contains(" within 600 ms.", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_wait_for_a_task_is_sent_in_seconds()
    {
        (TimeSpan Wait, string Query)[] waits =
        [
            (TimeSpan.Zero, "?a=1"),
            (TimeSpan.FromTicks(1), "?a=1&wait=0.0000001"),
            (TimeSpan.FromMilliseconds(1500), "?a=1&wait=1.5"),
            (TimeSpan.FromMinutes(1), "?a=1&wait=60"),
        ];
        var call = Calls.Create with { Query = new Query().Add("a", "1") };
        foreach (var (wait, query) in waits)
        {
            var waiting = call.WithTaskWait(wait);
            Assert.Equal((query, wait), (waiting.Query.Encoded(), waiting.ServerWait));
        }
        TimeSpan[] refused =
        [
            Timeout.InfiniteTimeSpan,
            TimeSpan.FromMinutes(1) + TimeSpan.FromTicks(1),
        ];
        foreach (var wait in refused)
        {
            Assert.Throws<ArgumentOutOfRangeException>("wait", () => call.WithTaskWait(wait));
        }
    }

    [Fact]
    public void A_bulk_call_needs_an_item()
    {
        var call = new Call(Routes.Users.BulkDelete);
        IReadOnlyList<string> users = [];
        var error = Assert.Throws<ArgumentException>("users", () =>
            call.WithItems(users, ListBodies.UserDeleteBulkOperation)
        );
        Assert.StartsWith(
            "A bulk call needs at least one item.",
            error.Message,
            StringComparison.Ordinal
        );
        users = null!;
        Assert.Throws<ArgumentNullException>("users", () =>
            call.WithItems(users, ListBodies.UserDeleteBulkOperation)
        );
        users = ["a", "b"];
        Assert.Equal(
            """{"idents":["a","b"]}"""u8.ToArray(),
            call.WithItems(users, ListBodies.UserDeleteBulkOperation).Body
        );
    }

    [Fact]
    public async Task A_call_is_prepared_once_for_all_attempts()
    {
        using var server = new RawServer(RawServer.Status(503), RawServer.Status(200));
        using var transport = Calls.To(server);
        var prepared = 0;
        var reply = await transport.SendAsync(
            Routes.Users.Get,
            async stop =>
            {
                await Task.Delay(1, stop);
                prepared++;
                return Calls.Read;
            },
            TestContext.Current.CancellationToken
        );
        Assert.Equal((200, 1, 2), (reply.StatusCode, prepared, server.Requests.Count));
    }

    [Fact]
    public async Task The_limit_of_a_call_covers_its_preparation()
    {
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(server, Calls.NoWaits with { ApiLimit = Limit });
        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() =>
            transport.SendAsync(Routes.Roles.List, NeverReady, CancellationToken.None)
        );
        Assert.Equal("Roles.ListAsync", error.Operation);
        Assert.Contains(" within 500 ms.", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task A_preparation_ends_with_the_caller_and_with_the_client()
    {
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(server);
        using var cancel = new CancellationTokenSource();
        var cancelled = transport.SendAsync(Routes.Users.Get, NeverReady, cancel.Token);
        await cancel.CancelAsync();
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        Assert.Equal(cancel.Token, error.CancellationToken);

        var disposed = transport.SendAsync(Routes.Users.Get, NeverReady, CancellationToken.None);
        transport.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => disposed);
        Assert.Equal(0, server.Connections);
    }

    /// <summary>A preparation can send a request, for the scope of the API key.</summary>
    [Fact]
    public async Task A_call_that_is_over_before_it_starts_is_not_prepared()
    {
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(server);
        var prepared = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            transport.SendAsync(Routes.Users.Get, Prepare, new CancellationToken(true))
        );
        transport.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            transport.SendAsync(Routes.Users.Get, Prepare, CancellationToken.None)
        );
        Assert.Equal(0, prepared);

        ValueTask<Call> Prepare(CancellationToken stop)
        {
            prepared++;
            return ValueTask.FromResult(Calls.Read);
        }
    }

    [Fact]
    public async Task The_exception_of_a_preparation_passes_through()
    {
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(server);
        foreach (var expected in new Exception[] { new IOException(), new TaskCanceledException() })
        {
            var error = await Record.ExceptionAsync(() =>
                transport.SendAsync(
                    Routes.Users.Get,
                    _ => ValueTask.FromException<Call>(expected),
                    TestContext.Current.CancellationToken
                )
            );
            Assert.Same(expected, error);
        }
        Assert.Equal(0, server.Connections);
    }

    private static async ValueTask<Call> NeverReady(CancellationToken stop)
    {
        await Task.Delay(TimeSpan.FromSeconds(20), stop);
        throw new TimeoutException("Nothing ended the preparation.");
    }
}
