using System.Globalization;
using System.Net;
using System.Net.Sockets;
using PermitLiveTests;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

public class RetryTests
{
    private const string NotFound = """{"error_code": "NOT_FOUND", "message": "No such role"}""";
    private const string NotInTenant = """{"message": "No such user found under tenant default"}""";

    /// <summary>What a proxy answers to a request without a login.</summary>
    private static readonly RawServer.Answer NoLogin = RawServer.Status(
        407,
        "",
        "Proxy-Authenticate: Basic realm=\"proxy\""
    );

    /// <summary>
    /// How often a server gets a request whose attempts all end the same way, for each rule: after
    /// a failure, after a refusal, after a failure or conflict, and never.
    /// </summary>
    [Theory]
    [InlineData("429", 4, 4, 4, 1)]
    [InlineData("500", 4, 1, 4, 1)]
    [InlineData("502", 4, 1, 4, 1)]
    [InlineData("503", 4, 1, 4, 1)]
    [InlineData("504", 4, 1, 4, 1)]
    [InlineData("599", 4, 1, 4, 1)]
    [InlineData("409", 1, 1, 4, 1)]
    [InlineData("no reply", 4, 1, 4, 1)]
    [InlineData("half a 200", 4, 1, 4, 1)]
    [InlineData("half a 429", 4, 4, 4, 1)]
    [InlineData("half a 503", 4, 1, 4, 1)]
    [InlineData("half a 409", 1, 1, 4, 1)]
    [InlineData("half a 401", 1, 1, 1, 1)]
    [InlineData("302", 1, 1, 1, 1)]
    [InlineData("400", 1, 1, 1, 1)]
    [InlineData("401", 1, 1, 1, 1)]
    [InlineData("404", 1, 1, 1, 1)]
    [InlineData("408", 1, 1, 1, 1)]
    [InlineData("422", 1, 1, 1, 1)]
    [InlineData("200", 1, 1, 1, 1)]
    public async Task A_server_gets_each_kind_of_call_as_often_as_its_rule_says(
        string outcome,
        int afterFailure,
        int afterRefusal,
        int afterFailureOrConflict,
        int never
    )
    {
        var kinds = RouteTests
            .Sent.Values.DistinctBy(route => (route.Method, route.Target, route.Retry))
            .ToList();
        Assert.Equal(4, kinds.DistinctBy(route => route.Retry).Count());
        foreach (var route in kinds)
        {
            var expected = route.Retry switch
            {
                Retry.AfterFailure => afterFailure,
                Retry.AfterRefusal => afterRefusal,
                Retry.AfterFailureOrConflict => afterFailureOrConflict,
                _ => never,
            };
            if (outcome == "no reply" && route.Method == HttpMethod.Get)
            {
                // .NET sends each of these attempts up to three times more.
                expected *= 4;
            }
            using var server = new RawServer(
                outcome.Split(' ') switch
                {
                    ["no", ..] => RawServer.Close,
                    ["half", .., var status] => RawServer.CutBody(Number(status)),
                    _ => RawServer.Status(Number(outcome)),
                }
            );
            using var transport = Calls.To(server);
            var error = await Record.ExceptionAsync(() => transport.SendAsync(Calls.Of(route)));
            Assert.Equal(outcome != "200", error is PermitException);
            Assert.True(
                expected == server.Requests.Count,
                $"{route.Method} with {route.Retry}: {server.Requests.Count} for {expected}"
            );
            Assert.Single(
                server.Requests.Select(request => (request.Line, request.Body)).Distinct()
            );
        }

        static int Number(string text) => int.Parse(text, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// When a connection ends without a reply, .NET sends a request without a content object up to
    /// three times more by itself, for each attempt of the SDK. Only a GET has no content object.
    /// </summary>
    [Theory]
    [InlineData("GET", 0, 4)]
    [InlineData("GET", 3, 16)]
    [InlineData("DELETE", 0, 1)]
    [InlineData("DELETE", 3, 4)]
    [InlineData("PUT", 0, 1)]
    [InlineData("PUT", 3, 4)]
    [InlineData("POST", 0, 1)]
    [InlineData("POST", 3, 1)]
    [InlineData("PATCH", 0, 1)]
    [InlineData("PATCH", 3, 1)]
    public async Task Net_itself_repeats_only_a_get(string method, int maxRetries, int expected)
    {
        var route = method switch
        {
            "GET" => Routes.Users.Get,
            "DELETE" => Routes.Users.Delete,
            "PUT" => Routes.Users.Sync,
            "POST" => Routes.Users.Create,
            _ => Routes.Users.Update,
        };
        Assert.Equal(method, route.Method.Method);
        var call = Calls.Of(route) with { Body = null };
        // The first attempt has a new connection, or one that the client used before.
        foreach (var before in new[] { 0, 1 })
        {
            using var server = new RawServer([
                .. Enumerable.Repeat(RawServer.Status(200), before),
                RawServer.Close,
            ]);
            using var transport = Calls.To(server, Calls.NoWaits with { MaxRetries = maxRetries });
            for (var i = 0; i < before; i++)
            {
                await transport.SendAsync(Calls.Read);
            }
            await Assert.ThrowsAsync<PermitConnectionException>(() => transport.SendAsync(call));
            Assert.Equal(before + expected, server.Requests.Count);
            Assert.Equal(expected, server.Connections);
        }
    }

    [Fact]
    public void Every_get_can_be_sent_again() =>
        Assert.All(RouteTests.Sent.Values.Where(route => route.Method == HttpMethod.Get), route =>
            Assert.Equal(Retry.AfterFailure, route.Retry)
        );

    [Fact]
    public async Task A_create_works_after_the_server_closed_the_idle_connection()
    {
        var closed = new TaskCompletionSource();
        using var server = new RawServer(
            async (request, connection, stopped) =>
            {
                await RawServer.Status(200)(request, connection, stopped);
                await connection.DisposeAsync();
                closed.SetResult();
            },
            RawServer.Status(200)
        );
        using var transport = Calls.To(server);
        await transport.SendAsync(Calls.Read);
        await closed.Task;
        await Task.Delay(TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken);
        await transport.SendAsync(Calls.Create);
        Assert.Equal((2, 2), (server.Requests.Count, server.Connections));
    }

    [Fact]
    public async Task A_call_returns_the_reply_of_the_attempt_that_worked()
    {
        using var server = new RawServer(
            RawServer.Status(503),
            RawServer.CutBody(200),
            RawServer.Status(429),
            RawServer.Status(201, "\"done\"")
        );
        using var transport = Calls.To(server);
        var reply = await transport.SendAsync(Calls.Read);
        Assert.Equal((201, "done"), (reply.StatusCode, reply.Read(JsonInput.Text)));
        Assert.Equal(4, server.Requests.Count);
    }

    [Fact]
    public async Task A_call_throws_the_failure_of_the_last_attempt()
    {
        using var server = new RawServer(
            RawServer.CutBody(200),
            RawServer.Status(503),
            RawServer.Status(500)
        );
        using var transport = Calls.To(server, Calls.NoWaits with { MaxRetries = 2 });
        var error = await Assert.ThrowsAsync<PermitServerException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.Equal((500, 3), (error.StatusCode, server.Requests.Count));
    }

    [Fact]
    public async Task A_conflict_with_the_own_attempt_is_sent_again()
    {
        var assign = Calls.Of(Routes.RoleAssignments.Assign);
        using var server = new RawServer(
            RawServer.Status(503),
            RawServer.Status(429),
            RawServer.Status(409),
            RawServer.Status(200)
        );
        using var transport = Calls.To(server);
        await transport.SendAsync(assign);
        Assert.Equal(4, server.Requests.Count);
    }

    [Fact]
    public async Task A_conflict_after_a_refusal_is_one_with_another_request()
    {
        var assign = Calls.Of(Routes.RoleAssignments.Assign);
        using var server = new RawServer(RawServer.Status(429), RawServer.Status(409));
        using var transport = Calls.To(server);
        await Assert.ThrowsAsync<PermitConflictException>(() => transport.SendAsync(assign));
        Assert.Equal(2, server.Requests.Count);
    }

    [Theory]
    [InlineData("DELETE", 503, NotFound, true)]
    [InlineData("DELETE", 503, NotInTenant, true)]
    [InlineData("DELETE", 0, NotFound, true)]
    [InlineData("DELETE", 429, NotFound, false)]
    [InlineData("DELETE", null, NotFound, false)]
    [InlineData("DELETE", 503, """{"detail": "Not Found"}""", false)]
    [InlineData("DELETE", 503, "<html>", false)]
    [InlineData("DELETE with a body", 503, NotFound, false)]
    [InlineData("DELETE", 503, """{"error_code": "OTHER"}""", false)]
    [InlineData("PUT", 503, NotFound, false)]
    [InlineData("GET", 503, NotFound, false)]
    public async Task Only_an_own_earlier_attempt_makes_a_missing_object_a_deleted_one(
        string kind,
        int? first,
        string body,
        bool isDeleted
    )
    {
        var call = kind switch
        {
            "DELETE" => Calls.Of(Routes.Users.Delete),
            "PUT" => Calls.Of(Routes.Users.Sync),
            "GET" => Calls.Read,
            _ => new Call(Routes.RoleAssignments.Unassign, "p", "e") { Body = "{}"u8.ToArray() },
        };
        var last = RawServer.Status(404, body);
        using var server = new RawServer(
            first switch
            {
                null => [last],
                0 => [RawServer.Close, last],
                _ => [RawServer.Status(first.Value), last],
            }
        );
        using var transport = Calls.To(server);
        var error = await Record.ExceptionAsync(() => transport.SendAsync(call));
        Assert.Equal(isDeleted, error is null);
        Assert.True(isDeleted || error is PermitNotFoundException);
        Assert.Equal(first is null ? 1 : 2, server.Requests.Count);
    }

    /// <summary>The status says whether the server can have deleted the object.</summary>
    [Theory]
    [InlineData(404, false, 1)]
    [InlineData(429, false, 2)]
    [InlineData(503, true, 2)]
    public async Task A_delete_takes_an_error_with_half_a_body_like_a_whole_one(
        int status,
        bool isDeleted,
        int requests
    )
    {
        using var server = new RawServer(
            RawServer.CutBody(status),
            RawServer.Status(404, NotFound)
        );
        using var transport = Calls.To(server);
        var error = await Record.ExceptionAsync(() =>
            transport.SendAsync(Calls.Of(Routes.Users.Delete))
        );
        Assert.Equal(isDeleted, error is null);
        Assert.True(isDeleted || error is PermitNotFoundException);
        Assert.Equal(requests, server.Requests.Count);
    }

    [Fact]
    public async Task Each_of_two_failures_can_have_deleted_the_object()
    {
        using var server = new RawServer(
            RawServer.Status(503),
            RawServer.Status(503),
            RawServer.Status(429),
            RawServer.Status(404, NotFound)
        );
        using var transport = Calls.To(server);
        await transport.SendAsync(Calls.Of(Routes.Users.Delete));
        Assert.Equal(4, server.Requests.Count);
    }

    /// <summary>The first attempt ends as the log line says, and the next one gets a 404.</summary>
    [Theory]
    [InlineData("HttpRequestException NameResolutionError")]
    [InlineData("HttpRequestException ConnectionError")]
    [InlineData("HttpRequestException ProxyTunnelError")]
    [InlineData("HttpRequestException SecureConnectionError")]
    public async Task An_attempt_without_a_connection_deleted_nothing(string failure)
    {
        var tunnel = RawServer.Tunnel(RawServer.Status(404, NotFound));
        var isRefused = failure.EndsWith("ProxyTunnelError", StringComparison.Ordinal);
        using var proxy = new RawServer(isRefused ? [RawServer.Status(502), tunnel] : [tunnel]);
        var connections = 0;
        var certificates = 0;
        using var logs = new Logs();
        using var transport = Calls.To(
            new Uri("https://api.example.com"),
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                {
                    handler.Proxy = new WebProxy(proxy.Url);
                    handler.ConnectCallback = ConnectAsync;
                    handler.SslOptions.RemoteCertificateValidationCallback = (_, _, _, _) =>
                        Interlocked.Increment(ref certificates) > 1
                        || !failure.EndsWith("SecureConnectionError", StringComparison.Ordinal);
                },
            },
            logs.CreateLogger("PermitSDK")
        );
        await Assert.ThrowsAsync<PermitNotFoundException>(() =>
            transport.SendAsync(Calls.Of(Routes.Users.Delete))
        );
        Assert.Contains($": {failure}, attempt 1, ", logs.Lines[0], StringComparison.Ordinal);

        async ValueTask<Stream> ConnectAsync(
            SocketsHttpConnectionContext context,
            CancellationToken stop
        )
        {
            if (Interlocked.Increment(ref connections) == 1)
            {
                switch (failure)
                {
                    case "HttpRequestException NameResolutionError":
                        throw new SocketException((int)SocketError.HostNotFound);
                    case "HttpRequestException ConnectionError":
                        throw new SocketException((int)SocketError.ConnectionRefused);
                }
            }
            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            await socket.ConnectAsync(context.DnsEndPoint, stop);
            return new NetworkStream(socket, ownsSocket: true);
        }
    }

    /// <summary>
    /// .NET has one time to connect for all attempts. The second attempt gets a connection that is
    /// open already, so that it cannot run out of this short time on a busy machine.
    /// </summary>
    [Fact]
    public async Task An_attempt_that_did_not_connect_in_time_deleted_nothing()
    {
        using var server = new RawServer(RawServer.Status(404, NotFound));
        using var open = new TcpClient();
        await open.ConnectAsync(
            IPAddress.Loopback,
            server.Port,
            TestContext.Current.CancellationToken
        );
        var connections = 0;
        using var logs = new Logs();
        using var transport = Calls.To(
            server,
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                {
                    handler.ConnectTimeout = TimeSpan.FromMilliseconds(50);
                    handler.ConnectCallback = async (_, stop) =>
                    {
                        if (Interlocked.Increment(ref connections) == 1)
                        {
                            await Task.Delay(Timeout.Infinite, stop);
                        }
                        return open.GetStream();
                    };
                },
            },
            logs.CreateLogger("PermitSDK")
        );
        await Assert.ThrowsAsync<PermitNotFoundException>(() =>
            transport.SendAsync(Calls.Of(Routes.Users.Delete))
        );
        Assert.Contains(": TimeoutException, attempt 1, ", logs.Lines[0], StringComparison.Ordinal);
    }

    /// <summary>
    /// .NET asks an object of the application for the login after the proxy has refused a request.
    /// </summary>
    [Theory]
    [InlineData(typeof(UnauthorizedAccessException))]
    [InlineData(typeof(InvalidOperationException))]
    public async Task A_failure_of_the_credentials_for_a_proxy_deleted_nothing(Type failure)
    {
        using var proxy = new RawServer(NoLogin, NoLogin, RawServer.Status(404, NotFound));
        using var transport = BehindLogin(proxy, New(failure));
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Of(Routes.Users.Delete))
        );
        Assert.IsType(failure, error.InnerException);
        Assert.Single(proxy.Requests);
    }

    /// <summary>
    /// .NET itself lets an IOException through as it is, if the connection to a proxy breaks in
    /// the middle of a login with NTLM or Negotiate. The proxy has refused the request by then.
    /// </summary>
    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(OperationCanceledException))]
    public async Task A_login_to_a_proxy_that_breaks_is_repeated_and_deleted_nothing(Type failure)
    {
        using var deleting = new RawServer(NoLogin, NoLogin, RawServer.Status(404, NotFound));
        using var delete = BehindLogin(deleting, New(failure));
        await Assert.ThrowsAsync<PermitNotFoundException>(() =>
            delete.SendAsync(Calls.Of(Routes.Users.Delete))
        );
        Assert.Equal(3, deleting.Requests.Count);

        using var reading = new RawServer(NoLogin, NoLogin, RawServer.Status(200));
        using var read = BehindLogin(reading, New(failure));
        await read.SendAsync(Calls.Read);
        Assert.Equal(3, reading.Requests.Count);
    }

    /// <summary>
    /// .NET throws the same error for two ends of a login with NTLM or Negotiate. It has no status
    /// if the proxy refuses the request and closes the connection. It has status 401 if a reply
    /// came that does not prove who sent it, and then the server may have done the work.
    /// </summary>
    [Theory]
    [InlineData(null, false)]
    [InlineData(HttpStatusCode.Unauthorized, true)]
    public async Task A_login_that_fails_can_have_deleted_the_object_only_after_a_reply(
        HttpStatusCode? status,
        bool isDone
    )
    {
        using var proxy = new RawServer(NoLogin, NoLogin, RawServer.Status(404, NotFound));
        var failure = new HttpRequestException(
            HttpRequestError.UserAuthenticationError,
            statusCode: status
        );
        using var transport = BehindLogin(proxy, failure);
        var error = await Record.ExceptionAsync(() =>
            transport.SendAsync(Calls.Of(Routes.Users.Delete))
        );
        Assert.Equal(isDone ? null : typeof(PermitNotFoundException), error?.GetType());
        Assert.Equal(3, proxy.Requests.Count);
    }

    /// <summary>
    /// .NET reads the address of the server from a new connection. If the server has reset it by
    /// then, a SocketException comes out as it is.
    /// </summary>
    [Fact]
    public async Task A_connection_that_the_server_resets_at_once_is_a_lost_one()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var server = new RawServer(RawServer.Status(404, NotFound));
        var attempts = 0;
        using var transport = Calls.To(
            server,
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                    handler.ConnectCallback = async (context, stop) =>
                    {
                        var isReset = Interlocked.Increment(ref attempts) != 5;
                        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
                        await socket.ConnectAsync(
                            isReset ? listener.LocalEndpoint : context.DnsEndPoint,
                            stop
                        );
                        if (isReset)
                        {
                            using var accepted = await listener.AcceptSocketAsync(stop);
                            accepted.Close(0);
                            socket.Poll(TimeSpan.FromSeconds(20), SelectMode.SelectRead);
                        }
                        return new NetworkStream(socket, ownsSocket: true);
                    },
            }
        );
        await Assert.ThrowsAsync<PermitConnectionException>(() => transport.SendAsync(Calls.Read));
        Assert.Equal(4, attempts);

        // The request was never sent, so this DELETE did not remove the object.
        attempts = 3;
        var error = await Record.ExceptionAsync(() =>
            transport.SendAsync(Calls.Of(Routes.Users.Delete))
        );
        // Windows can still return the address after the reset. Then the DELETE may have been sent.
        if (error is not null || !OperatingSystem.IsWindows())
        {
            Assert.IsType<PermitNotFoundException>(error);
        }
        Assert.Equal(5, attempts);
        Assert.Single(server.Requests);
    }

    /// <summary>So many retries would double the wait beyond the largest number.</summary>
    [Fact]
    public async Task Each_wait_is_twice_as_long_up_to_five_seconds()
    {
        var limit = TimeSpan.FromMinutes(10);
        var time = new SkippingTime(limit);
        using var server = new RawServer(RawServer.Status(503));
        using var transport = Calls.To(server, LongestWaits(time, limit) with { MaxRetries = 70 });
        await Assert.ThrowsAsync<PermitServerException>(() => transport.SendAsync(Calls.Read));
        Assert.Equal(
            [0.2, 0.4, 0.8, 1.6, 3.2, .. Enumerable.Repeat(5.0, 65)],
            time.Waits.Select(wait => Math.Round(wait.TotalSeconds, 3))
        );
    }

    [Fact]
    public void A_wait_is_random_up_to_the_longest()
    {
        var longest = TimeSpan.FromSeconds(5);
        var settings = new TransportSettings();
        var waits = Enumerable.Range(0, 1000).Select(_ => settings.Jitter(longest)).ToList();
        Assert.InRange(waits.Min(), TimeSpan.Zero, longest / 10);
        Assert.InRange(waits.Max(), longest * 0.9, longest);
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("7", 7)]
    [InlineData("60", 60)]
    [InlineData("Wed, 21 Oct 2015 07:28:00 GMT", 0)]
    [InlineData("soon", 0.2)]
    [InlineData("-1", 0.2)]
    [InlineData("99999999999999999999", 0.2)]
    public async Task A_wait_is_the_one_that_the_server_asks_for(string value, double seconds)
    {
        var limit = TimeSpan.FromSeconds(90);
        foreach (var status in new[] { 429, 503 })
        {
            var time = new SkippingTime(limit);
            using var server = new RawServer(
                RawServer.Status(status, "", $"Retry-After: {value}"),
                RawServer.Status(200)
            );
            using var transport = Calls.To(server, LongestWaits(time, limit));
            await transport.SendAsync(Calls.Read);
            Assert.Equal(seconds, time.Waits.Sum(wait => wait.TotalSeconds));
        }
    }

    [Fact]
    public async Task A_server_can_name_the_time_of_the_next_attempt()
    {
        var limit = TimeSpan.FromSeconds(90);
        var time = new SkippingTime(limit);
        var next = DateTimeOffset.UtcNow.AddSeconds(30).ToString("R", CultureInfo.InvariantCulture);
        using var server = new RawServer(
            RawServer.Status(429, "", $"Retry-After: {next}"),
            RawServer.Status(200)
        );
        using var transport = Calls.To(server, LongestWaits(time, limit));
        await transport.SendAsync(Calls.Read);
        Assert.InRange(Assert.Single(time.Waits).TotalSeconds, 15, 30);
    }

    [Theory]
    [InlineData(61, 1)]
    [InlineData(50, 2)]
    public async Task A_wait_that_is_too_long_ends_the_call_at_once(int seconds, int requests)
    {
        var limit = TimeSpan.FromSeconds(90);
        var time = new SkippingTime(limit);
        using var server = new RawServer(RawServer.Status(429, "", $"Retry-After: {seconds}"));
        using var transport = Calls.To(server, LongestWaits(time, limit));
        var error = await Assert.ThrowsAsync<PermitRateLimitedException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.Equal(TimeSpan.FromSeconds(seconds), error.RetryAfter);
        Assert.Equal((requests, requests - 1), (server.Requests.Count, time.Waits.Count));
    }

    /// <summary>
    /// The API can refuse all writes for a minute. A refusal that does not end must still fail.
    /// </summary>
    [Theory]
    [InlineData(60, true)]
    [InlineData(600, false)]
    public async Task The_live_tests_wait_until_the_api_takes_writes_again(
        int seconds,
        bool isTaken
    )
    {
        var time = new SkippingTime(WriteLimit.Timeout);
        using var server = new RawServer(
            (request, connection, stopped) =>
            {
                var isOver = time.Waits.Sum(wait => wait.TotalSeconds) >= seconds;
                return RawServer.Status(isOver ? 200 : 429)(request, connection, stopped);
            }
        );
        var settings = new TransportSettings
        {
            ApiLimit = WriteLimit.Timeout,
            MaxRetries = WriteLimit.MaxRetries,
            Time = time,
        };
        using var transport = Calls.To(server, settings);
        var error = await Record.ExceptionAsync(() => transport.SendAsync(Calls.Create));
        Assert.Equal(isTaken ? null : typeof(PermitRateLimitedException), error?.GetType());
    }

    private static TransportSettings LongestWaits(TimeProvider time, TimeSpan limit) =>
        new()
        {
            ApiLimit = limit,
            Time = time,
            Jitter = longest => longest,
        };

    private static Exception New(Type type) => (Exception)Activator.CreateInstance(type)!;

    /// <summary>Returns a transport whose login to a proxy fails the first time.</summary>
    private static Transport BehindLogin(RawServer proxy, Exception failure) =>
        Calls.To(
            new Uri("http://api.example.com"),
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                    handler.Proxy = new WebProxy(proxy.Url)
                    {
                        Credentials = new CredentialsAfterFailure(failure),
                    },
            }
        );

    /// <summary>Credentials that work only from the second time on.</summary>
    private sealed class CredentialsAfterFailure(Exception failure) : ICredentials
    {
        private int calls;

        public NetworkCredential GetCredential(Uri uri, string authType) =>
            Interlocked.Increment(ref calls) == 1
                ? throw failure
                : new NetworkCredential("user", "password");
    }
}
