using PermitSDK;

namespace PermitTests;

public class ClientTests
{
    private const string ScopeBody =
        "{\"organization_id\":\"o\",\"project_id\":\"p\",\"environment_id\":\"e\"}";

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void A_client_needs_an_api_key(string key)
    {
        var options = new PermitClientOptions { ApiKey = key };
        Assert.Throws<ArgumentException>("options.ApiKey", () => new Permit(options));
    }

    [Fact]
    public void A_client_needs_the_addresses_of_servers()
    {
        var ftp = new Uri("ftp://example.com");
        Assert.Throws<ArgumentException>("options.ApiUrl", () =>
            new Permit(new PermitClientOptions { ApiKey = "test-key", ApiUrl = ftp })
        );
        Assert.Throws<ArgumentException>("options.PdpUrl", () =>
            new Permit(new PermitClientOptions { ApiKey = "test-key", PdpUrl = ftp })
        );
    }

    /// <summary>Only this test sets a real variable. No other one needs it to be missing.</summary>
    [Fact]
    public void The_environment_can_hold_the_settings()
    {
        const string Variable = "PERMIT_API_KEY";
        var before = Environment.GetEnvironmentVariable(Variable);
        try
        {
            Environment.SetEnvironmentVariable(Variable, null);
            Assert.Throws<ArgumentException>("options.ApiKey", () => Permit.FromEnvironment());
            Environment.SetEnvironmentVariable(Variable, "test-key");
            using var logs = new Logs();
            using var client = Permit.FromEnvironment(logs);
            Assert.Single(logs.Lines);
        }
        finally
        {
            Environment.SetEnvironmentVariable(Variable, before);
        }
    }

    [Fact]
    public void A_client_logs_its_addresses_and_never_its_api_key()
    {
        using var logs = new Logs();
        var options = new PermitClientOptions
        {
            ApiKey = "test-key",
            ApiUrl = new Uri("https://api.example.com/base"),
            PdpUrl = new Uri("http://pdp:7000"),
        };
        using var client = new Permit(options, logs);
        Assert.Equal(
            "PermitSDK Debug: Created a client for the API at https://api.example.com"
                + " and the PDP at http://pdp:7000.",
            Assert.Single(logs.Lines)
        );
    }

    [Theory]
    [InlineData("http://api.example.com:81/base", "http://api.example.com:81")]
    [InlineData("https://api.example.com:81/base", null)]
    [InlineData("http://api.localhost:8000", "http://api.localhost:8000")]
    [InlineData("http://[fe80::1%eth0]:8000", "http://[fe80::1%eth0]:8000")]
    [InlineData("http://localhost:8000", null)]
    [InlineData("http://127.0.0.1:8000", null)]
    [InlineData("http://[::1]:8000", null)]
    public void Warns_when_the_api_key_travels_unencrypted(string url, string? server)
    {
        using var logs = new Logs();
        var options = new PermitClientOptions { ApiKey = "test-key", ApiUrl = new Uri(url) };
        using var client = new Permit(options, logs);
        var warning =
            $"PermitSDK Warning: The API address {server} does not use HTTPS,"
            + " so the API key is sent unencrypted.";
        Assert.Equal(server is null ? [] : [warning], logs.Lines.Skip(1));
    }

    [Fact]
    public void A_client_can_be_closed_twice()
    {
        var client = new Permit(new PermitClientOptions { ApiKey = "test-key" });
        client.Dispose();
        client.Dispose();
    }

    [Fact]
    public async Task The_settings_reach_the_calls()
    {
        using var server = new RawServer(RawServer.Status(503));
        var configured = new List<bool>();
        var options = OptionsFor(server);
        options.MaxRetries = 0;
        options.ConfigureHandler = handler => configured.Add(handler.UseProxy);
        using var client = new Permit(options);
        await Assert.ThrowsAsync<PermitServerException>(() => client.GetScopeAsync(Stop));
        Assert.Single(server.Requests);
        Assert.Equal("Bearer test-key", server.Requests[0].Header("Authorization"));
        Assert.Equal(2, configured.Count);
    }

    [Fact]
    public async Task A_client_reads_the_scope_of_its_key_once()
    {
        using var server = new RawServer(RawServer.Status(200, ScopeBody));
        using var client = new Permit(OptionsFor(server), new SentCalls());
        using var view = client.WithTimeout(TimeSpan.FromSeconds(20));
        var expected = new Scope { Project = "p", Environment = "e" };
        Assert.Equal(expected, await client.GetScopeAsync(Stop));
        Assert.Equal(expected, await view.GetScopeAsync(Stop));
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task A_view_can_have_another_scope()
    {
        using var server = new RawServer(RawServer.Status(200, ScopeBody));
        var options = OptionsFor(server);
        (options.Project, options.Environment) = ("main", "production");
        using var client = new Permit(options);
        using var staging = client.WithScope("main", "staging");
        Assert.Equal("production", (await client.GetScopeAsync(Stop)).Environment);
        Assert.Equal("staging", (await staging.GetScopeAsync(Stop)).Environment);
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public void A_client_needs_options() =>
        Assert.Throws<ArgumentNullException>("options", () => new Permit(null!));

    [Fact]
    public void A_view_refuses_what_the_options_refuse()
    {
        using var client = new Permit(new PermitClientOptions { ApiKey = "test-key" });
        Assert.Throws<ArgumentException>("project", () => client.WithScope(null!, "staging"));
        Assert.Throws<ArgumentException>("project", () => client.WithScope("a/b", "staging"));
        Assert.Throws<ArgumentException>("environment", () => client.WithScope("main", null!));
        Assert.Throws<ArgumentException>("environment", () => client.WithScope("main", ""));
        Assert.Throws<ArgumentOutOfRangeException>("timeout", () =>
            client.WithTimeout(TimeSpan.Zero)
        );
        Assert.Throws<ArgumentOutOfRangeException>("timeout", () =>
            client.WithTimeout(Timeout.InfiniteTimeSpan)
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Disposing_a_client_ends_its_calls_and_those_of_its_views(bool isView)
    {
        RawServer? server = null;
        server = new RawServer(
            (request, connection, stopped) => server!.Stall(request, connection, stopped)
        );
        using var stalled = server;
        using var client = new Permit(OptionsFor(server));
        using var view = client.WithTimeout(TimeSpan.FromSeconds(60));
        var call = (isView ? view : client).GetScopeAsync(Stop);
        await server.WaitForRequestsAsync(1, call);
        Assert.False(call.IsCompleted);
        client.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => call);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => view.GetScopeAsync(Stop));
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Disposing_a_view_leaves_the_client_open()
    {
        using var server = new RawServer(RawServer.Status(200, ScopeBody));
        using var client = new Permit(OptionsFor(server));
        var view = client.WithTimeout(TimeSpan.FromSeconds(20));
        view.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => view.GetScopeAsync(Stop));
        Assert.Equal("e", (await client.GetScopeAsync(Stop)).Environment);
    }

    [Fact]
    public async Task A_call_can_be_cancelled()
    {
        using var server = new RawServer(RawServer.Status(200, ScopeBody));
        using var client = new Permit(OptionsFor(server));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.GetScopeAsync(new CancellationToken(true))
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task A_test_double_needs_no_settings()
    {
        using Permit client = new Double();
        Assert.Equal("test", (await client.GetScopeAsync(Stop)).Project);
        var error = Assert.Throws<InvalidOperationException>(() =>
            client.WithScope("main", "staging")
        );
        Assert.Equal(
            "WithScope has no result in this test double. Override the method.",
            error.Message
        );
        error = Assert.Throws<InvalidOperationException>(() =>
            client.WithTimeout(TimeSpan.FromSeconds(1))
        );
        Assert.Equal(
            "WithTimeout has no result in this test double. Override the method.",
            error.Message
        );
        var ofAllPages = Assert.Throws<InvalidOperationException>(() =>
            client.ListAllLocalRoleAssignmentsAsync(cancellationToken: Stop)
        );
        Assert.Equal(
            "ListAllLocalRoleAssignmentsAsync has no result in this test double."
                + " Override the method.",
            ofAllPages.Message
        );
    }

    private static PermitClientOptions OptionsFor(RawServer server) =>
        new()
        {
            ApiKey = "test-key",
            ApiUrl = server.Url,
            PdpUrl = server.Url,
        };

    private sealed class Double : Permit
    {
        public override Task<Scope> GetScopeAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new Scope { Project = "test" });
    }
}
