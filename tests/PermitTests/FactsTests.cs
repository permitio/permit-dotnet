using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>
/// Writes of facts that go through the PDP, and how the PDP waits for the change.
/// </summary>
public class FactsTests
{
    private const string KeyScope = "GET /v2/api-key/scope HTTP/1.1";
    private const string ScopeBody =
        "{\"organization_id\":\"o\",\"project_id\":\"p\",\"environment_id\":\"e\"}";

    private static readonly Call Create = CallOf(Routes.Users.Create);
    private static readonly Call Get = CallOf(Routes.Users.Get);
    private static readonly RawServer.Answer Empty = RawServer.Status(200);

    private static readonly Dictionary<string, Route> Waiting = RouteTests
        .Sent.Values.Where(route => route.OnPdp is not null)
        .ToDictionary(route => route.Operation);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public static TheoryData<string> Writes => [.. Waiting.Keys];

    /// <summary>The PDP has a route of its own for each write that it can wait for.</summary>
    [Fact]
    public void Are_those_that_the_spec_of_the_pdp_has()
    {
        using var spec = JsonDocument.Parse(
            File.ReadAllText(Repository.PathOf("api-specs/pdp-container.json"))
        );
        var documented = spec
            .RootElement.GetProperty("paths")
            .EnumerateObject()
            .Where(path => path.Name.StartsWith("/facts/", StringComparison.Ordinal))
            .SelectMany(path =>
                path.Value.EnumerateObject()
                    .Select(method => $"{method.Name.ToUpperInvariant()} {path.Name}")
            );
        Assert.Equal(
            documented.Order(StringComparer.Ordinal),
            Waiting
                .Values.Select(route => $"{route.OnPdp!.Method} {route.OnPdp.Template}")
                .Order(StringComparer.Ordinal)
        );
        Assert.Equal(11, Waiting.Count);
    }

    [Theory]
    [MemberData(nameof(Writes))]
    public async Task Go_through_the_pdp(string operation)
    {
        using var api = new RawServer(Empty);
        using var pdp = new RawServer(Empty);
        using var caller = To(api, pdp);
        var call = CallOf(Waiting[operation]) with { Query = new Query().Add("a", "b") };
        await caller.SendAsync(call, Stop);
        var path = call.Route.OnPdp!.Path([.. call.Keys]);
        var request = Assert.Single(pdp.Requests);
        Assert.Equal($"{call.Route.Method} {path}?a=b HTTP/1.1", request.Line);
        Assert.Equal(call.Body is null ? "" : "{\"a\":1}", request.Body);
        Assert.Equal("Bearer synthetic-key", request.Header("Authorization"));
        Assert.Null(request.Header("X-Wait-Timeout"));
        Assert.Null(request.Header("X-Timeout-Policy"));
        Assert.Equal(0, api.Connections);
    }

    [Fact]
    public async Task Go_to_the_api_by_default()
    {
        using var api = new RawServer(RawServer.Status(200, ScopeBody), Empty);
        using var pdp = new RawServer(Empty);
        using var caller = To(api, pdp, options => options.FactsViaPdp = false);
        await caller.SendAsync(Create, Stop);
        Assert.Equal([KeyScope, "POST /v2/facts/p/e/users HTTP/1.1"], LinesOf(api));
        Assert.Equal(0, pdp.Connections);
    }

    [Fact]
    public async Task Are_the_only_calls_that_leave_the_api()
    {
        using var api = new RawServer(
            RawServer.Status(200, ScopeBody),
            Empty,
            Empty,
            RawServer.Status(200, "[]")
        );
        using var pdp = new RawServer(Empty);
        using var caller = To(api, pdp, WaitTenSeconds);
        await caller.SendAsync(Get, Stop);
        await caller.SendAsync(CallOf(Routes.Users.Delete), Stop);
        await caller.ListAsync(new Call(Routes.Users.List), null, JsonInput.Text, Stop);
        await caller.SendAsync(Calls.Check, Stop);
        Assert.Equal(
            [
                KeyScope,
                "GET /v2/facts/p/e/users/k HTTP/1.1",
                "DELETE /v2/facts/p/e/users/k HTTP/1.1",
                "GET /v2/facts/p/e/users?page=1 HTTP/1.1",
            ],
            LinesOf(api)
        );
        Assert.Equal(["POST /allowed HTTP/1.1"], LinesOf(pdp));
        Assert.All(api.Requests.Concat(pdp.Requests), request =>
            Assert.Null(request.Header("X-Wait-Timeout"))
        );
    }

    [Fact]
    public async Task Send_the_wait_of_the_client()
    {
        using var server = new RawServer(Empty);
        using var caller = To(server, server, options =>
            (options.WaitForSync, options.SyncPolicy) = (TimeSpan.FromSeconds(1.5), SyncPolicy.Fail)
        );
        using var hasty = caller.WithTimeout(TimeSpan.FromSeconds(20));
        await caller.SendAsync(Create, Stop);
        await hasty.SendAsync(Create, Stop);
        Assert.Equal([("1.5", "fail"), ("1.5", "fail")], WaitsOf(server));
    }

    [Fact]
    public async Task Send_the_wait_of_a_view_with_the_policy_of_the_client()
    {
        using var server = new RawServer(Empty);
        using var caller = To(server, server, options =>
        {
            WaitTenSeconds(options);
            options.SyncPolicy = SyncPolicy.Fail;
        });
        await caller.WithWaitForSync(TimeSpan.Zero, null).SendAsync(Create, Stop);
        await caller
            .WithWaitForSync(TimeSpan.FromSeconds(3), SyncPolicy.Ignore)
            .SendAsync(Create, Stop);
        await caller.SendAsync(Create, Stop);
        Assert.Equal([("0", "fail"), ("3", "ignore"), ("10", "fail")], WaitsOf(server));
    }

    [Theory]
    [InlineData(null, SyncPolicy.Fail, null)]
    [InlineData(SyncPolicy.Ignore, SyncPolicy.Fail, "ignore")]
    [InlineData(SyncPolicy.Fail, SyncPolicy.Ignore, "fail")]
    public async Task Send_the_policy_of_the_client_also_in_a_view_of_a_waiting_view(
        SyncPolicy? ofClient,
        SyncPolicy ofView,
        string? expected
    )
    {
        using var server = new RawServer(Empty);
        using var caller = To(server, server, options =>
        {
            WaitTenSeconds(options);
            options.SyncPolicy = ofClient;
        });
        var view = caller.WithWaitForSync(TimeSpan.FromSeconds(3), ofView);
        await view.WithWaitForSync(TimeSpan.FromSeconds(5), null).SendAsync(Create, Stop);
        await view.WithWaitForSync(TimeSpan.FromSeconds(6), ofView).SendAsync(Create, Stop);
        var given = ofView == SyncPolicy.Fail ? "fail" : "ignore";
        Assert.Equal([("5", expected), ("6", given)], WaitsOf(server));
    }

    [Fact]
    public async Task Leave_the_policy_to_the_pdp_if_nothing_sets_it()
    {
        using var server = new RawServer(Empty);
        using var caller = To(server, server);
        await caller.WithWaitForSync(TimeSpan.FromSeconds(3), null).SendAsync(Create, Stop);
        await caller.SendAsync(Create, Stop);
        Assert.Equal([("3", null), (null, null)], WaitsOf(server));
    }

    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "0.0000001")]
    [InlineData(5_000_000, "0.5")]
    [InlineData(864_000_000_000, "86400")]
    public async Task Write_the_wait_in_seconds(long ticks, string expected)
    {
        using var server = new RawServer(Empty);
        using var caller = To(server, server, options =>
            options.WaitForSync = TimeSpan.FromTicks(ticks)
        );
        await caller.SendAsync(Create, Stop);
        Assert.Equal([(expected, null)], WaitsOf(server));
    }

    /// <summary>A waiting view must not look as if it waited for these.</summary>
    [Fact]
    public async Task A_waiting_view_refuses_the_calls_that_cannot_wait()
    {
        using var server = new RawServer(Empty);
        using var caller = To(server, server);
        var view = caller.WithWaitForSync(TimeSpan.FromSeconds(3), null);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            view.SendAsync(Get, Stop)
        );
        Assert.Equal(
            "The PDP cannot wait for Users.GetAsync. Call it on a service without a wait of its"
                + " own.",
            error.Message
        );
        var list = new Call(Routes.Users.List);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            view.ListAsync(list, null, JsonInput.Text, Stop)
        );
        Assert.Throws<InvalidOperationException>(() =>
            view.ListAllAsync(list, null, JsonInput.Text, cancellationToken: Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public void Only_the_pdp_can_wait()
    {
        using var server = new RawServer(Empty);
        using var caller = To(server, server, options => options.FactsViaPdp = false);
        var error = Assert.Throws<InvalidOperationException>(() =>
            caller.WithWaitForSync(TimeSpan.FromSeconds(3), null)
        );
        Assert.Contains("FactsViaPdp", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_view_refuses_a_wait_that_nothing_can_do()
    {
        using var server = new RawServer(Empty);
        using var caller = To(server, server);
        foreach (var wait in new[] { TimeSpan.FromTicks(-1), TimeSpan.FromDays(1.1) })
        {
            Assert.Throws<ArgumentOutOfRangeException>("timeout", () =>
                caller.WithWaitForSync(wait, null)
            );
        }
        Assert.Throws<ArgumentOutOfRangeException>("policy", () =>
            caller.WithWaitForSync(TimeSpan.Zero, (SyncPolicy)2)
        );
    }

    [Fact]
    public async Task Refuse_another_scope_and_leave_its_other_calls_alone()
    {
        using var api = new RawServer(Empty);
        using var pdp = new RawServer(Empty);
        using var caller = To(api, pdp);
        using var other = caller.WithScope(new Scope { Project = "p2", Environment = "e2" });
        using var hasty = other.WithTimeout(TimeSpan.FromSeconds(20));
        Caller[] callers = [other, hasty, other.WithWaitForSync(TimeSpan.FromSeconds(3), null)];
        foreach (var wrong in callers)
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                wrong.SendAsync(Create, Stop)
            );
            Assert.StartsWith("Users.CreateAsync ", error.Message, StringComparison.Ordinal);
            Assert.Contains("FactsViaPdp", error.Message, StringComparison.Ordinal);
        }
        Assert.Equal((0, 0), (api.Connections, pdp.Connections));
        await other.SendAsync(Get, Stop);
        await caller.SendAsync(Create, Stop);
        Assert.Equal(["GET /v2/facts/p2/e2/users/k HTTP/1.1"], LinesOf(api));
        Assert.Equal(["POST /facts/users HTTP/1.1"], LinesOf(pdp));
    }

    [Fact]
    public async Task Go_to_the_api_in_another_scope_without_the_pdp()
    {
        using var server = new RawServer(Empty);
        using var caller = To(server, server, options => options.FactsViaPdp = false);
        using var other = caller.WithScope(new Scope { Project = "p2", Environment = "e2" });
        await other.SendAsync(Create, Stop);
        Assert.Equal(["POST /v2/facts/p2/e2/users HTTP/1.1"], LinesOf(server));
    }

    /// <summary>
    /// The PDP has the API do the work, so the limit for checks would be too short.
    /// </summary>
    [Fact]
    public async Task Have_the_time_limit_of_the_api_and_the_wait_on_top()
    {
        using var server = new RawServer(
            async (request, connection, stopped) =>
            {
                await Task.Delay(600, stopped);
                await Empty(request, connection, stopped);
            }
        );
        using var patient = To(server, server, options =>
            options.PdpTimeout = TimeSpan.FromMilliseconds(100)
        );
        await patient.SendAsync(Create, Stop);
        using var hasty = To(server, server, options =>
            options.ApiTimeout = TimeSpan.FromMilliseconds(100)
        );
        await hasty.WithWaitForSync(TimeSpan.FromSeconds(20), null).SendAsync(Create, Stop);
        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() =>
            hasty.SendAsync(Create, Stop)
        );
        Assert.Contains("the PDP at ", error.Message, StringComparison.Ordinal);
        Assert.Contains(" within 100 ms.", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Throw_when_the_change_does_not_arrive_in_time()
    {
        using var server = new RawServer(
            RawServer.Status(424, "{\"detail\":\"Timeout waiting for update to be received\"}")
        );
        using var caller = To(server, server, options => options.MaxRetries = 3);
        var error = await Assert.ThrowsAsync<PermitApiException>(() =>
            caller.WithWaitForSync(TimeSpan.Zero, SyncPolicy.Fail).SendAsync(Create, Stop)
        );
        Assert.Equal(424, error.StatusCode);
        Assert.Contains("Permit made the change", error.Message, StringComparison.Ordinal);
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 1)]
    public async Task Keep_a_retry_rule_that_is_stricter_for_one_call(bool isStrict, int expected)
    {
        using var server = new RawServer(RawServer.Status(503));
        using var caller = To(server, server, options => options.MaxRetries = 1);
        var route = Routes.RoleAssignments.Assign;
        var call = CallOf(isStrict ? route with { Retry = Retry.AfterRefusal } : route);
        await Assert.ThrowsAsync<PermitServerException>(() => caller.SendAsync(call, Stop));
        Assert.Equal(expected, server.Requests.Count);
    }

    [Fact]
    public async Task Refuse_a_key_that_the_client_does_not_send_to_the_pdp()
    {
        using var api = new RawServer(RawServer.Status(200, ScopeBody), Empty);
        using var pdp = new RawServer(Empty);
        using var caller = To(api, pdp);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            caller.SendAsync(new Call(Routes.Users.Update, "a?b"), Stop)
        );
        await caller.SendAsync(new Call(Routes.Users.Get, "a?b"), Stop);
        Assert.Equal(0, pdp.Connections);
        Assert.Equal(2, api.Requests.Count);
    }

    [Theory]
    [InlineData("https://cloudpdp.api.permit.io", true, true)]
    [InlineData("https://CloudPDP.api.permit.io.:443/", true, true)]
    [InlineData("https://cloudpdp.api.permit.io", false, false)]
    [InlineData("https://pdp.example.com", true, false)]
    public void Warn_about_the_cloud_pdp(string url, bool factsViaPdp, bool expected)
    {
        using var logs = new Logs();
        var options = new PermitClientOptions
        {
            ApiKey = "test-key",
            PdpUrl = new Uri(url),
            FactsViaPdp = factsViaPdp,
        };
        using var client = new Permit(options, logs);
        const string Warning =
            "PermitSDK Warning: FactsViaPdp is set, and the cloud PDP does not take facts. Use the"
            + " address of a PDP container.";
        Assert.Equal(expected ? [Warning] : [], logs.Lines.Skip(1));
    }

    /// <summary>Returns a call as a service makes it, without the keys of the scope.</summary>
    private static Call CallOf(Route route)
    {
        var call = Calls.Of(route);
        return route.IsInScope ? call with { Keys = call.Keys[2..] } : call;
    }

    private static void WaitTenSeconds(PermitClientOptions options) =>
        options.WaitForSync = TimeSpan.FromSeconds(10);

    /// <summary>Returns a caller that sends facts through the PDP, and nothing twice.</summary>
    private static Caller To(
        RawServer api,
        RawServer pdp,
        Action<PermitClientOptions>? change = null
    )
    {
        var options = new PermitClientOptions
        {
            ApiKey = Calls.Key.Reveal(),
            ApiUrl = api.Url,
            PdpUrl = pdp.Url,
            MaxRetries = 0,
            FactsViaPdp = true,
        };
        change?.Invoke(options);
        return new Caller(ClientSettings.From(options, _ => null), NullLogger.Instance);
    }

    private static IEnumerable<string> LinesOf(RawServer server) =>
        server.Requests.Select(request => request.Line);

    private static IEnumerable<(string? Wait, string? Policy)> WaitsOf(RawServer server) =>
        server.Requests.Select(request =>
            (request.Header("X-Wait-Timeout"), request.Header("X-Timeout-Policy"))
        );
}
