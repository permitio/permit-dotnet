using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

public class ConnectionTests
{
    private const int MaxBody = 64 << 20;
    private const int LongestQuestion = 2 << 20;
    private const string NoBody = "The body of the reply could not be read.";
    private const string TooLong =
        "The PDP refuses a request of more than 2 MB. Split it into several calls.";
    private const string CheckTheApi = "Check the API address, and that this machine can reach it.";
    private const string CheckThePdp =
        "Check that the PDP is running, and that the PDP address is right."
        + " Inside a container, localhost is that container and not its host.";

    /// <summary>
    /// The status of a proxy that refuses a connection, and the user part of its address. Each
    /// piece of a user name or a password has the word "canary".
    /// </summary>
    public static MatrixTheoryData<int, string> ProxyLogins =>
        new(
            [502, 403, 407],
            [
                "canary-user:canary-word",
                "canary-user",
                ":canary-word",
                "canary-user:canary:canary",
                "canary-user:canary%40canary",
                "canary-user:canary%2Fcanary%3Fcanary%23canary%5Ccanary",
                "canary-user:canary%20canary%27canary%22canary%25canary",
                "canary-user:canary canary'canary",
            ]
        );

    [Fact]
    public async Task Every_request_names_the_sdk_and_has_no_other_headers()
    {
        var version = typeof(Permit)
            .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
            .InformationalVersion.Split('+')[0];
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(server);
        var query = new Query().Add("page", "2");
        await transport.SendAsync(new Call(Routes.Users.List, "p", "e") { Query = query });
        await transport.SendAsync(Calls.Of(Routes.Users.Delete));
        await transport.SendAsync(Calls.Check);
        string[] always =
        [
            $"Host: 127.0.0.1:{server.Port}",
            "Authorization: Bearer synthetic-key",
            "Accept: application/json",
            $"User-Agent: permit-dotnet/{version} (.NET {Environment.Version})",
            "X-Permit-Sdk-Language: dotnet",
            $"X-Permit-Sdk-Version: dotnet:{version}",
        ];
        Assert.Collection(
            server.Requests,
            list =>
            {
                Assert.Equal("GET /v2/facts/p/e/users?page=2 HTTP/1.1", list.Line);
                Assert.Equivalent(always, list.Headers, strict: true);
            },
            delete =>
            {
                Assert.Equal("DELETE /v2/facts/k/k/users/k HTTP/1.1", delete.Line);
                Assert.Equivalent(always.Append("Content-Length: 0"), delete.Headers, strict: true);
            },
            check =>
            {
                Assert.Equal(("POST /allowed HTTP/1.1", "{\"a\":1}"), (check.Line, check.Body));
                Assert.Equivalent(
                    always.Concat(["Content-Type: application/json", "Content-Length: 7"]),
                    check.Headers,
                    strict: true
                );
            }
        );
        Assert.Matches(new Regex(@"^\d+\.\d+\.\d+"), version);
    }

    [Theory]
    [InlineData(301)]
    [InlineData(302)]
    [InlineData(303)]
    [InlineData(307)]
    [InlineData(308)]
    public async Task A_redirect_is_not_followed(int status)
    {
        using var other = new RawServer(RawServer.Status(200, """{"allow": true}"""));
        using var server = new RawServer(
            RawServer.Status(status, "", $"Location: {other.Url}allowed")
        );
        using var transport = Calls.To(
            server,
            new TransportSettings { ConfigureHandler = handler => handler.AllowAutoRedirect = true }
        );
        var error = await Assert.ThrowsAsync<PermitApiException>(() =>
            transport.SendAsync(Calls.Check)
        );
        Assert.Equal((status, 0), (error.StatusCode, other.Connections));
    }

    [Fact]
    public async Task A_cookie_is_not_sent_back()
    {
        using var server = new RawServer(RawServer.Status(200, "", "Set-Cookie: a=b; Path=/"));
        using var transport = Calls.To(
            server,
            new TransportSettings { ConfigureHandler = handler => handler.UseCookies = true }
        );
        await transport.SendAsync(Calls.Read);
        await transport.SendAsync(Calls.Read);
        await transport.SendAsync(Calls.Check);
        await transport.SendAsync(Calls.Check);
        Assert.Equal(4, server.Requests.Count);
        Assert.All(server.Requests, request => Assert.Null(request.Header("Cookie")));
    }

    [Fact]
    public async Task Other_credentials_never_replace_the_api_key()
    {
        using var server = new RawServer(
            RawServer.Status(401, "", "WWW-Authenticate: Basic realm=\"other\"")
        );
        using var transport = Calls.To(
            server,
            new TransportSettings
            {
                ConfigureHandler = handler =>
                    handler.Credentials = new NetworkCredential("user", "password"),
            }
        );
        await Assert.ThrowsAsync<PermitUnauthorizedException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Calls_share_connections_but_the_api_and_the_pdp_do_not()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var transport = Calls.To(server);
        for (var i = 0; i < 3; i++)
        {
            await transport.SendAsync(Calls.Read);
            await transport.SendAsync(Calls.Check);
        }
        Assert.Equal((6, 2), (server.Requests.Count, server.Connections));
    }

    [Fact]
    public async Task Many_calls_run_at_the_same_time()
    {
        const int Count = 50;
        var all = new TaskCompletionSource();
        using var server = new RawServer(
            async (request, connection, stopped) =>
            {
                await all.Task.WaitAsync(stopped);
                await RawServer.Status(200, $"\"{request.Line}\"")(request, connection, stopped);
            }
        );
        using var transport = Calls.To(server);
        var calls = Enumerable
            .Range(0, Count)
            .Select(i => transport.SendAsync(new Call(Routes.Users.Get, "p", "e", $"user-{i}")))
            .ToList();
        await server.WaitForRequestsAsync(Count, calls);
        all.SetResult();
        var replies = await Task.WhenAll(calls);
        Assert.Equal(
            Enumerable.Range(0, Count).Select(i => $"GET /v2/facts/p/e/users/user-{i} HTTP/1.1"),
            replies.Select(reply => reply.Read(JsonInput.Text))
        );
    }

    /// <summary>
    /// The thread of a window waits like this, and runs nothing until it is done. The first call
    /// also has to ask for the project and the environment.
    /// </summary>
    [Fact]
    public async Task A_caller_can_block_its_synchronization_context()
    {
        const string Scope =
            """{"organization_id": "o", "project_id": "p", "environment_id": "e"}""";
        using var server = new RawServer(
            RawServer.Status(503),
            RawServer.Status(200, Scope),
            RawServer.Status(200, "[]"),
            RawServer.Status(503),
            RawServer.Status(200, """{"allow": true}""")
        );
        using var permit = Calls.ClientOf(server, options =>
            (options.Project, options.Environment) = (null, null)
        );
        var stop = TestContext.Current.CancellationToken;
        var isAllowed = await Task
            .Factory.StartNew(
                () =>
                {
                    SynchronizationContext.SetSynchronizationContext(new BlockedContext());
                    permit.Users.ListAsync(null, stop).GetAwaiter().GetResult();
                    var check = permit.CheckAsync("u", "read", "document", null, stop);
                    return check.GetAwaiter().GetResult();
                },
                stop,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default
            )
            .WaitAsync(TimeSpan.FromSeconds(20), stop);
        Assert.True(isAllowed);
        Assert.Equal(5, server.Requests.Count);
    }

    [Fact]
    public async Task A_changed_dns_name_is_seen()
    {
        using var first = new RawServer(RawServer.Status(200, "\"first\""));
        using var second = new RawServer(RawServer.Status(200, "\"second\""));
        var port = first.Port;
        using var transport = Calls.To(
            new Uri("http://permit.example.com"),
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                {
                    Assert.Equal(TimeSpan.FromMinutes(2), handler.PooledConnectionLifetime);
                    Assert.Equal(TimeSpan.FromSeconds(30), handler.PooledConnectionIdleTimeout);
                    handler.PooledConnectionLifetime = TimeSpan.FromMilliseconds(200);
                    handler.UseProxy = false;
                    handler.ConnectCallback = (_, stop) => ConnectAsync(port, stop);
                },
            }
        );
        Assert.Equal("first", (await transport.SendAsync(Calls.Read)).Read(JsonInput.Text));
        port = second.Port;
        await Task.Delay(500, TestContext.Current.CancellationToken);
        Assert.Equal("second", (await transport.SendAsync(Calls.Read)).Read(JsonInput.Text));
    }

    [Fact]
    public async Task Disposing_a_transport_closes_its_connections()
    {
        using var server = new RawServer(RawServer.Status(200));
        var connections = new List<Stream>();
        using var transport = Calls.To(
            server,
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                    handler.ConnectCallback = async (_, stop) =>
                    {
                        connections.Add(await ConnectAsync(server.Port, stop));
                        return connections[^1];
                    },
            }
        );
        await transport.SendAsync(Calls.Read);
        await transport.SendAsync(Calls.Check);
        transport.Share(null).Dispose();
        Assert.Equal([true, true], connections.Select(connection => connection.CanRead));
        transport.Dispose();
        Assert.Equal([false, false], connections.Select(connection => connection.CanRead));
    }

    [Fact]
    public async Task A_proxy_is_not_used_for_a_server_on_the_same_machine()
    {
        using var proxy = new RawServer(RawServer.Status(200, "\"proxy\""));
        using var server = new RawServer(RawServer.Status(200, "\"server\""));
        var settings = new TransportSettings
        {
            ConfigureHandler = handler => handler.Proxy = new WebProxy(proxy.Url),
        };
        using var transport = new Transport(
            Endpoint.Api(new Uri("http://api.example.com"), Calls.Key),
            Endpoint.Pdp(server.Url, Calls.Key),
            settings,
            NullLogger.Instance
        );
        Assert.Equal("proxy", (await transport.SendAsync(Calls.Read)).Read(JsonInput.Text));
        Assert.Equal("server", (await transport.SendAsync(Calls.Check)).Read(JsonInput.Text));
        Assert.Equal(
            "GET http://api.example.com/v2/facts/k/k/users/k HTTP/1.1",
            Assert.Single(proxy.Requests).Line
        );
    }

    /// <summary>Without its own setting, a handler uses the proxy of the environment.</summary>
    [Theory]
    [InlineData("http://127.0.0.1:7766", false)]
    [InlineData("http://[::1]:7766", false)]
    [InlineData("http://localhost:7766", false)]
    [InlineData("http://LOCALHOST:7766", false)]
    [InlineData("http://localhost.:7766", false)]
    [InlineData("http://pdp.localhost:7766", false)]
    [InlineData("http://a.PDP.LocalHost.:7766", false)]
    [InlineData("http://localhost.example.com:7766", true)]
    [InlineData("http://pdp.localhost.example.com:7766", true)]
    [InlineData("http://pdp-localhost:7766", true)]
    [InlineData("http://pdp:7000", true)]
    [InlineData("https://api.example.com", true)]
    public void Only_a_server_on_another_machine_can_have_a_proxy(string url, bool expected)
    {
        var usesProxy = new List<bool>();
        using var transport = Calls.To(
            new Uri(url),
            new TransportSettings { ConfigureHandler = handler => usesProxy.Add(handler.UseProxy) }
        );
        Assert.Equal([expected, expected], usesProxy);
    }

    [Fact]
    public async Task A_proxy_gets_its_own_login_and_the_server_the_api_key()
    {
        var atServer = new ConcurrentQueue<RawServer.Request>();
        using var proxy = new RawServer(
            RawServer.Status(407, "", "Proxy-Authenticate: Basic realm=\"proxy\""),
            RawServer.Tunnel(
                (request, connection, stopped) =>
                {
                    atServer.Enqueue(request);
                    return RawServer.Status(200)(request, connection, stopped);
                }
            )
        );
        using var transport = Calls.To(
            new Uri("https://api.example.com"),
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                {
                    handler.Proxy = new WebProxy(proxy.Url)
                    {
                        Credentials = new NetworkCredential("user", "password"),
                    };
                    handler.SslOptions.RemoteCertificateValidationCallback = (_, own, _, _) =>
                        own?.Subject == "CN=test";
                },
            }
        );
        await transport.SendAsync(Calls.Read);
        Assert.Equal(
            [null, "Basic " + Convert.ToBase64String("user:password"u8)],
            proxy.Requests.Select(request => request.Header("Proxy-Authorization"))
        );
        Assert.All(proxy.Requests, request => Assert.Null(request.Header("Authorization")));
        var received = Assert.Single(atServer);
        Assert.Equal("Bearer synthetic-key", received.Header("Authorization"));
        Assert.Null(received.Header("Proxy-Authorization"));
    }

    [Theory]
    [InlineData("http://api.example.com")]
    [InlineData("https://api.example.com")]
    public async Task A_proxy_that_wants_a_password_is_named(string api)
    {
        using var proxy = new RawServer(
            RawServer.Status(407, "", "Proxy-Authenticate: Basic realm=\"proxy\"")
        );
        using var transport = Calls.To(
            new Uri(api),
            Calls.NoWaits with
            {
                ConfigureHandler = handler => handler.Proxy = new WebProxy(proxy.Url),
            }
        );
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.Equal(
            $"Users.GetAsync: no reply from the Permit API at {api}. The proxy asked for a"
                + " user name and a password (status 407).",
            error.Message
        );
        Assert.Single(proxy.Requests);
    }

    [Theory]
    [MemberData(nameof(ProxyLogins))]
    public async Task No_exception_or_log_line_shows_the_login_of_a_proxy(int status, string login)
    {
        using var proxy = new RawServer(RawServer.Status(status));
        using var logs = new Logs();
        using var transport = Calls.To(
            new Uri("https://api.example.com"),
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                    handler.Proxy = new WebProxy(new Uri($"http://{login}@127.0.0.1:{proxy.Port}")),
            },
            logs.CreateLogger("PermitSDK")
        );
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.StartsWith("CONNECT api.example.com:443 ", proxy.Requests[0].Line);
        Assert.NotEmpty(logs.Lines);
        Assert.Null(error.InnerException);
        Assert.Empty(error.Data);
        Assert.All(logs.Lines.Append(error.ToString()), text =>
            Assert.DoesNotContain("canary", text, StringComparison.Ordinal)
        );
        string[] reasons =
            status == 407
                ? ["user name and a password", "407"]
                : ["HttpRequestException", $"//[REDACTED]@127.0.0.1:{proxy.Port}/", $"{status}"];
        Assert.All(reasons, reason =>
            Assert.Contains(reason, error.Message, StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task A_proxy_that_refuses_a_connection_is_named()
    {
        using var proxy = new RawServer(RawServer.Status(502));
        using var transport = Calls.To(
            new Uri("https://api.example.com"),
            Calls.NoWaits with
            {
                ConfigureHandler = handler => handler.Proxy = new WebProxy(proxy.Url),
            }
        );
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.Contains($"{proxy.Url}", error.Message, StringComparison.Ordinal);
        Assert.Contains("502", error.Message, StringComparison.Ordinal);
        Assert.IsType<HttpRequestException>(error.InnerException);
    }

    [Fact]
    public async Task The_message_says_why_a_certificate_is_not_trusted()
    {
        using var proxy = new RawServer(RawServer.Tunnel(RawServer.Status(200)));
        using var transport = Calls.To(
            new Uri("https://api.example.com"),
            Calls.NoWaits with
            {
                MaxRetries = 0,
                ConfigureHandler = handler => handler.Proxy = new WebProxy(proxy.Url),
            }
        );
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.Contains(
            " AuthenticationException: The remote certificate is invalid",
            error.Message,
            StringComparison.Ordinal
        );
        Assert.IsType<HttpRequestException>(error.InnerException);
    }

    /// <summary>The text of .NET says only that sending or copying failed.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_message_says_that_the_reply_ended_early(bool hasStarted)
    {
        using var server = new RawServer(hasStarted ? RawServer.CutBody(200) : RawServer.Close);
        using var transport = Calls.To(server);
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Create)
        );
        Assert.Contains(
            " HttpIOException: The response ended prematurely",
            error.Message,
            StringComparison.Ordinal
        );
    }

    /// <summary>
    /// The PDP closes the connection to a longer question, often before the client can read its
    /// status 413. It passes the writes of facts on to the API, whatever their length.
    /// </summary>
    [Theory]
    [InlineData("POST /allowed/bulk", LongestQuestion + 1, TooLong)]
    [InlineData("POST /allowed/bulk", LongestQuestion, CheckThePdp)]
    [InlineData("POST /allowed/bulk", 7, CheckThePdp)]
    [InlineData("POST /facts/users", LongestQuestion + 1, CheckThePdp)]
    [InlineData("POST /v2/facts/{proj_id}/{env_id}/users", LongestQuestion + 1, CheckTheApi)]
    public async Task The_message_names_the_limit_of_the_pdp_when_a_longer_upload_breaks(
        string route,
        int length,
        string advice
    )
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var transport = Calls.To(
            new Uri($"http://{listener.LocalEndpoint}"),
            Calls.NoWaits with
            {
                MaxRetries = 0,
            }
        );
        var sending = transport.SendAsync(
            Calls.Of(RouteTests.Sent[route]) with
            {
                Body = new byte[length],
            }
        );
        var stop = TestContext.Current.CancellationToken;
        var accepting = listener.AcceptSocketAsync(stop).AsTask();
        // A call that fails before it connects ends the test too.
        if (await Task.WhenAny(accepting, sending) == accepting)
        {
            using var connection = await accepting;
            await connection.ReceiveAsync(new byte[1000], stop);
            connection.Close(0);
        }
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() => sending);
        Assert.EndsWith($"). {advice}", error.Message, StringComparison.Ordinal);
    }

    /// <summary>Nothing of the request was on its way, so its length is not the reason.</summary>
    [Fact]
    public async Task The_message_of_a_long_request_says_to_check_a_pdp_that_does_not_run()
    {
        using var transport = Calls.To(
            new Uri("http://127.0.0.1:7766"),
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                    handler.ConnectCallback = (_, _) =>
                        throw new SocketException((int)SocketError.ConnectionRefused),
            }
        );
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Check with { Body = new byte[LongestQuestion + 1] })
        );
        Assert.EndsWith($"). {CheckThePdp}", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_reply_can_be_long()
    {
        var text = new string('a', 5_000_000);
        using var server = new RawServer(RawServer.Status(200, $"\"{text}\""));
        using var transport = Calls.To(server);
        Assert.Equal(text, (await transport.SendAsync(Calls.Read)).Read(JsonInput.Text));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_reply_over_the_limit_fails(bool hasLength)
    {
        RawServer? flood = null;
        flood = new RawServer(
            hasLength
                ? (_, connection, stopped) =>
                    RawServer.WriteAsync(connection, RawServer.Head(200, MaxBody + 1, []), stopped)
                : (request, connection, stopped) => flood!.Flood(request, connection, stopped)
        );
        using var server = flood;
        using var transport = Calls.To(server);
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.EndsWith(
            "the body is longer than 67108864 bytes",
            error.Message,
            StringComparison.Ordinal
        );
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task An_error_with_a_long_body_keeps_its_status()
    {
        var body = $$"""{"message": "{{new string('a', 2 << 20)}}"}""";
        using var server = new RawServer(RawServer.Status(400, body));
        using var transport = Calls.To(server);
        var error = await Assert.ThrowsAsync<PermitApiException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.Equal((400, null), (error.StatusCode, error.Detail));
        Assert.Equal($"Users.GetAsync: status 400. {NoBody}", error.Message);
    }

    [Theory]
    [InlineData(302, typeof(PermitApiException))]
    [InlineData(401, typeof(PermitUnauthorizedException))]
    [InlineData(404, typeof(PermitNotFoundException))]
    [InlineData(409, typeof(PermitConflictException))]
    [InlineData(422, typeof(PermitValidationException))]
    [InlineData(429, typeof(PermitRateLimitedException))]
    [InlineData(503, typeof(PermitServerException))]
    public async Task An_error_with_half_a_body_keeps_its_status(int status, Type type)
    {
        using var server = new RawServer(
            RawServer.CutBody(status, "X-Request-ID: req-1", "Retry-After: 7")
        );
        using var transport = Calls.To(server, Calls.NoWaits with { MaxRetries = 0 });
        var error = await Assert.ThrowsAnyAsync<PermitApiException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.IsType(type, error);
        Assert.Equal((status, "req-1", null), (error.StatusCode, error.RequestId, error.Detail));
        Assert.Equal($"Users.GetAsync: status {status} (request req-1). {NoBody}", error.Message);
        if (error is PermitRateLimitedException limited)
        {
            Assert.Equal(TimeSpan.FromSeconds(7), limited.RetryAfter);
        }
    }

    /// <summary>.NET has other exceptions for such a body than for a lost connection.</summary>
    [Theory]
    [InlineData("gzip")]
    [InlineData("deflate")]
    [InlineData("br")]
    public async Task A_body_that_cannot_be_decompressed_is_a_lost_one(string encoding)
    {
        var settings = Calls.NoWaits with
        {
            ConfigureHandler = handler => handler.AutomaticDecompression = DecompressionMethods.All,
        };
        var header = $"Content-Encoding: {encoding}";
        using var server = new RawServer(RawServer.Status(200, "not compressed", header));
        using var transport = Calls.To(server, settings);
        var lost = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.NotNull(lost.InnerException);
        Assert.Equal(4, server.Requests.Count);
        await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Create)
        );
        Assert.Equal(5, server.Requests.Count);

        using var refusing = new RawServer(RawServer.Status(401, "not compressed", header));
        using var refused = Calls.To(refusing, settings);
        var error = await Assert.ThrowsAsync<PermitUnauthorizedException>(() =>
            refused.SendAsync(Calls.Read)
        );
        Assert.Equal($"Users.GetAsync: status 401. {NoBody}", error.Message);
        Assert.Single(refusing.Requests);
    }

    [Fact]
    public async Task A_proxy_with_an_unknown_scheme_fails_at_once()
    {
        using var logs = new Logs();
        using var transport = Calls.To(
            new Uri("http://api.example.com"),
            Calls.NoWaits with
            {
                ConfigureHandler = handler => handler.Proxy = new WebProxy("ftp://127.0.0.1:9"),
            },
            logs.CreateLogger("PermitSDK")
        );
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.IsType<NotSupportedException>(error.InnerException);
        Assert.Contains(
            ": NotSupportedException, attempt 1, ",
            Assert.Single(logs.Lines),
            StringComparison.Ordinal
        );
    }

    /// <summary>
    /// .NET asks such an object of the application, and lets its exception through.
    /// </summary>
    [Fact]
    public async Task An_exception_of_the_credentials_for_a_proxy_is_the_cause()
    {
        using var proxy = new RawServer(
            RawServer.Status(407, "", "Proxy-Authenticate: Basic realm=\"proxy\"")
        );
        using var transport = Calls.To(
            new Uri("http://api.example.com"),
            Calls.NoWaits with
            {
                ConfigureHandler = handler =>
                    handler.Proxy = new WebProxy(proxy.Url)
                    {
                        Credentials = new BrokenCredentials(),
                    },
            }
        );
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.IsType<UnauthorizedAccessException>(error.InnerException);
        Assert.Contains(
            "(UnauthorizedAccessException: synthetic)",
            error.Message,
            StringComparison.Ordinal
        );
    }

    /// <summary>The reply came, so the server must not get the request again.</summary>
    [Fact]
    public async Task An_exception_of_the_logger_is_no_lost_reply()
    {
        using var server = new RawServer(RawServer.Status(200));
        using var transport = Calls.To(server, null, new BrokenLogger());
        await Assert.ThrowsAsync<IOException>(() => transport.SendAsync(Calls.Read));
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task An_error_names_its_request()
    {
        const string Body = """{"error_code": "FORBIDDEN", "message": "No access"}""";
        using var server = new RawServer(RawServer.Status(403, Body, "X-Request-ID: req-1"));
        using var transport = Calls.To(server);
        var error = await Assert.ThrowsAsync<PermitForbiddenException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.Equal(("FORBIDDEN", "req-1"), (error.Code, error.RequestId));
    }

    [Theory]
    [InlineData("", "the body is empty")]
    [InlineData("<html>", "the body is not valid JSON")]
    [InlineData("{}", "the body must be a text")]
    public async Task A_reply_that_cannot_be_read_is_unexpected(string body, string problem)
    {
        using var server = new RawServer(RawServer.Status(200, body, "X-Request-ID: req-1"));
        using var transport = Calls.To(server);
        var reply = await transport.SendAsync(Calls.Read);
        var error = Assert.Throws<PermitUnexpectedResponseException>(() =>
            reply.Read(JsonInput.Text)
        );
        Assert.Equal((200, "req-1"), (error.StatusCode, error.RequestId));
        Assert.Null(error.InnerException);
        Assert.EndsWith($": {problem}", error.Message, StringComparison.Ordinal);
    }

    /// <summary>The connection ends before the announced length, but after complete JSON.</summary>
    [Fact]
    public async Task A_reply_that_ends_early_throws_even_if_its_json_is_complete()
    {
        using var server = new RawServer(
            CutAfter(Calls.SampleOf("UserRead")),
            CutAfter("""{"allow":true}""")
        );
        using var permit = Calls.ClientOf(server, options => options.MaxRetries = 0);
        var stop = TestContext.Current.CancellationToken;
        await Assert.ThrowsAsync<PermitConnectionException>(() => permit.Users.GetAsync("u", stop));
        await Assert.ThrowsAsync<PermitConnectionException>(() =>
            permit.CheckAsync("u", "read", "document", null, stop)
        );
        Assert.Equal(2, server.Requests.Count);
    }

    /// <summary>The API and the writes of facts can have each of these statuses.</summary>
    [Theory]
    [InlineData(201)]
    [InlineData(202)]
    [InlineData(203)]
    [InlineData(204)]
    [InlineData(206)]
    public async Task Only_a_question_to_the_pdp_needs_status_200(int status)
    {
        using var server = new RawServer(RawServer.Status(status));
        using var transport = Calls.To(server);
        var refused = new List<string>();
        foreach (var (name, route) in RouteTests.Sent)
        {
            var error = await Record.ExceptionAsync(() => transport.SendAsync(Calls.Of(route)));
            if (error is not null)
            {
                Assert.IsType<PermitUnexpectedResponseException>(error);
                refused.Add(name);
            }
        }
        Assert.Equal(
            [
                "GET /.well-known/authzen-configuration",
                "GET /local/role_assignments",
                "POST /access/v1/evaluation",
                "POST /access/v1/evaluations",
                "POST /access/v1/search/action",
                "POST /access/v1/search/resource",
                "POST /access/v1/search/subject",
                "POST /allowed",
                "POST /allowed/all-tenants",
                "POST /allowed/bulk",
                "POST /allowed_url",
                "POST /authorized_users",
                "POST /user-permissions",
                "POST /user-tenants",
            ],
            refused.Order(StringComparer.Ordinal)
        );
        Assert.Equal(RouteTests.Sent.Count, server.Requests.Count);
    }

    [Fact]
    public async Task Each_attempt_is_logged_without_keys_or_bodies()
    {
        using var server = new RawServer(
            RawServer.Status(503, "secret-reply"),
            RawServer.Close,
            RawServer.Status(200, "secret-reply")
        );
        using var logs = new Logs();
        using var transport = Calls.To(server, null, logs.CreateLogger("PermitSDK"));
        await transport.SendAsync(
            new Call(Routes.Users.Sync, "p", "e", "secret-user")
            {
                Body = "secret-body"u8.ToArray(),
            }
        );
        Assert.Collection(
            logs.Lines.Select(line => Regex.Replace(line, @"\d+ ms$", "N ms")),
            line => Assert.Equal(LineOf("status 503", 1), line),
            line => Assert.Equal(LineOf("HttpRequestException ResponseEnded", 2), line),
            line => Assert.Equal(LineOf("status 200", 3), line)
        );

        static string LineOf(string outcome, int attempt) =>
            $"PermitSDK Debug: Users.SyncAsync to the Api: {outcome}, attempt {attempt}, N ms";
    }

    /// <summary>A context whose thread is busy, so that it never runs what it gets.</summary>
    private sealed class BlockedContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state) { }
    }

    private sealed class BrokenCredentials : ICredentials
    {
        public NetworkCredential GetCredential(Uri uri, string authType) =>
            throw new UnauthorizedAccessException("synthetic");
    }

    /// <summary>A logger that cannot write its first line.</summary>
    private sealed class BrokenLogger : ILogger
    {
        private int lines;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            if (Interlocked.Increment(ref lines) == 1)
            {
                throw new IOException("synthetic");
            }
        }
    }

    /// <summary>Announces 100 bytes more than the body has, and closes the connection.</summary>
    private static RawServer.Answer CutAfter(string body) =>
        async (_, connection, stopped) =>
        {
            var head = RawServer.Head(200, body.Length + 100, []);
            await RawServer.WriteAsync(connection, head + body, stopped);
            await connection.DisposeAsync();
        };

    private static async ValueTask<Stream> ConnectAsync(int port, CancellationToken stop)
    {
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
        await socket.ConnectAsync(IPAddress.Loopback, port, stop);
        return new NetworkStream(socket, ownsSocket: true);
    }
}
