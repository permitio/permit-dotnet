using Microsoft.Extensions.Logging.Abstractions;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>How a client fills in the scope, and what its calls share.</summary>
public class CallerTests
{
    private const string KeyScope = "GET /v2/api-key/scope HTTP/1.1";
    private const string ScopeBody =
        "{\"organization_id\":\"o\",\"project_id\":\"p\",\"environment_id\":\"e\"}";

    private static readonly Call GetUser = new(Routes.Users.Get, "anna");
    private static readonly RawServer.Answer ScopeReply = RawServer.Status(200, ScopeBody);
    private static readonly RawServer.Answer Empty = RawServer.Status(200);

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_first_call_reads_the_scope_of_the_key()
    {
        using var server = new RawServer(ScopeReply, Empty);
        using var caller = To(server);
        await caller.SendAsync(GetUser, Stop);
        await caller.SendAsync(GetUser, Stop);
        const string Get = "GET /v2/facts/p/e/users/anna HTTP/1.1";
        Assert.Equal([KeyScope, Get, Get], LinesOf(server));
    }

    [Fact]
    public async Task A_call_outside_of_an_environment_needs_no_scope()
    {
        using var server = new RawServer(Empty);
        using var caller = To(server);
        await caller.SendAsync(new Call(Routes.Environments.Get, "p2", "e2"), Stop);
        await caller.SendAsync(new Call(Routes.Client.Check), Stop);
        Assert.Equal(
            ["GET /v2/projects/p2/envs/e2 HTTP/1.1", "POST /allowed HTTP/1.1"],
            LinesOf(server)
        );
    }

    [Fact]
    public async Task Twenty_first_calls_send_one_request_for_the_scope()
    {
        using var server = new RawServer(Script(ScopeReply));
        using var caller = To(server);
        var calls = Enumerable.Range(0, 20).Select(_ => caller.SendAsync(GetUser, Stop));
        await Task.WhenAll(calls);
        Assert.Equal(1, LinesOf(server).Count(line => line == KeyScope));
        Assert.Equal(21, server.Requests.Count);
    }

    [Fact]
    public async Task The_first_caller_can_cancel_without_the_others()
    {
        var release = new TaskCompletionSource();
        using var server = new RawServer(Script(After(release.Task, ScopeReply)));
        using var caller = To(server);
        using var first = new CancellationTokenSource();
        var cancelled = caller.SendAsync(GetUser, first.Token);
        await server.WaitForRequestsAsync(1, cancelled);
        var others = Enumerable.Range(0, 19).Select(_ => caller.SendAsync(GetUser, Stop)).ToList();

        await first.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        release.SetResult();

        await Task.WhenAll(others);
        Assert.Equal(1, LinesOf(server).Count(line => line == KeyScope));
        Assert.Equal(20, server.Requests.Count);
    }

    [Fact]
    public async Task One_time_limit_covers_the_scope_and_the_call()
    {
        var limit = TimeSpan.FromMilliseconds(1000);
        var time = new ManualTime();
        var release = new TaskCompletionSource();
        RawServer? server = null;
        server = new RawServer(
            Script(After(release.Task, ScopeReply), (request, connection, stopped) =>
                server!.Stall(request, connection, stopped)
            )
        );
        using var stalled = server;
        using var caller = To(server, limit, time);
        var call = caller.SendAsync(GetUser, Stop);
        await server.WaitForRequestsAsync(1, call);
        Assert.Contains(limit, time.Timers);
        release.SetResult();
        await server.WaitForRequestsAsync(2, call);
        Assert.Single(time.Timers, limit);

        time.EndTimers();
        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() =>
            call.WaitAsync(Patience, Stop)
        );
        Assert.Equal("Users.GetAsync", error.Operation);
        Assert.Contains(" within 1000 ms.", error.Message, StringComparison.Ordinal);
        Assert.Equal(2, server.Requests.Count);
    }

    [Fact]
    public async Task A_call_that_times_out_leaves_the_request_for_the_scope_to_the_next()
    {
        var release = new TaskCompletionSource();
        using var server = new RawServer(Script(After(release.Task, ScopeReply)));
        using var caller = To(server);
        using var hasty = caller.WithTimeout(TimeSpan.FromMilliseconds(100));
        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() =>
            hasty.SendAsync(GetUser, Stop)
        );
        Assert.Equal("Users.GetAsync", error.Operation);
        hasty.Dispose();
        var next = caller.SendAsync(GetUser, Stop);
        release.SetResult();
        await next;
        Assert.Equal([KeyScope, "GET /v2/facts/p/e/users/anna HTTP/1.1"], LinesOf(server));
    }

    /// <summary>
    /// The reply to the first request is lost, and the API answers all later ones.
    /// </summary>
    [Fact]
    public async Task A_call_asks_for_the_scope_again_after_five_seconds_without_a_reply()
    {
        RawServer? server = null;
        server = new RawServer(
            (request, connection, stopped) => server!.Stall(request, connection, stopped),
            ScopeReply,
            Empty
        );
        using var stalled = server;
        var time = new ManualTime();
        using var caller = To(server, time: time);
        var first = caller.SendAsync(GetUser, Stop);
        await server.WaitForRequestsAsync(1, first);
        time.Now = TimeSpan.FromSeconds(4.9);
        var second = caller.SendAsync(GetUser, Stop);

        time.Now = TimeSpan.FromSeconds(5);
        var third = caller.SendAsync(GetUser, Stop);
        await Task.WhenAll(first, second, third).WaitAsync(Patience, Stop);
        await caller.SendAsync(GetUser, Stop);

        const string Get = "GET /v2/facts/p/e/users/anna HTTP/1.1";
        Assert.Equal([KeyScope, KeyScope, Get, Get, Get, Get], LinesOf(server));
    }

    /// <summary>A slow API: the second request gets no reply, or fails after the first.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_scope_of_an_older_request_ends_the_wait_for_a_younger_one(bool fails)
    {
        var release = new TaskCompletionSource();
        var fail = new TaskCompletionSource();
        using var server = new RawServer(
            After(release.Task, ScopeReply),
            After(fail.Task, RawServer.Status(401)),
            Empty
        );
        var time = new ManualTime();
        using var caller = To(server, time: time);
        var older = caller.SendAsync(GetUser, Stop);
        await server.WaitForRequestsAsync(1, older);
        time.Now = TimeSpan.FromSeconds(5);
        var younger = caller.SendAsync(GetUser, Stop);
        await server.WaitForRequestsAsync(2, older, younger);

        release.SetResult();
        await older.WaitAsync(Patience, Stop);
        if (fails)
        {
            fail.SetResult();
        }
        await younger.WaitAsync(Patience, Stop);

        const string Get = "GET /v2/facts/p/e/users/anna HTTP/1.1";
        Assert.Equal([KeyScope, KeyScope, Get, Get], LinesOf(server));
    }

    [Fact]
    public async Task Closing_the_client_ends_the_calls_that_wait_for_two_requests()
    {
        RawServer? server = null;
        server = new RawServer(
            (request, connection, stopped) => server!.Stall(request, connection, stopped)
        );
        using var stalled = server;
        var time = new ManualTime();
        using var caller = To(server, time: time);
        var older = caller.SendAsync(GetUser, Stop);
        await server.WaitForRequestsAsync(1, older);
        time.Now = TimeSpan.FromSeconds(5);
        var younger = caller.SendAsync(GetUser, Stop);
        await server.WaitForRequestsAsync(2, older, younger);

        caller.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => older.WaitAsync(Patience, Stop));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => younger.WaitAsync(Patience, Stop));
    }

    /// <summary>The clock jumps over each limit but that of the call.</summary>
    [Theory]
    [InlineData(20, 30)]
    [InlineData(40, 40)]
    public async Task The_request_for_the_scope_has_its_own_limit(int limit, int expected)
    {
        RawServer? server = null;
        server = new RawServer(
            (request, connection, stopped) => server!.Stall(request, connection, stopped)
        );
        using var stalled = server;
        var limitOfCall = TimeSpan.FromSeconds(50);
        var time = new SkippingTime(limitOfCall);
        using var caller = To(server, TimeSpan.FromSeconds(limit), time);
        using var patient = caller.WithTimeout(limitOfCall);
        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() =>
            patient.SendAsync(GetUser, Stop)
        );
        Assert.Contains($" within {expected}000 ms.", error.Message, StringComparison.Ordinal);
        Assert.Contains(TimeSpan.FromSeconds(expected), time.Waits);
    }

    [Fact]
    public async Task Asking_for_the_scope_ends_at_the_limit_of_the_client()
    {
        RawServer? server = null;
        server = new RawServer(
            (request, connection, stopped) => server!.Stall(request, connection, stopped)
        );
        using var stalled = server;
        using var caller = To(server, TimeSpan.FromMilliseconds(100));
        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() =>
            caller.GetScopeAsync(Stop)
        );
        Assert.Contains(" within 100 ms.", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_failure_of_the_scope_names_its_operation_and_is_not_kept()
    {
        using var server = new RawServer(RawServer.Status(401), ScopeReply, Empty);
        using var caller = To(server);
        var error = await Assert.ThrowsAsync<PermitUnauthorizedException>(() =>
            caller.SendAsync(GetUser, Stop)
        );
        Assert.Equal("GetScopeAsync", error.Operation);
        await caller.SendAsync(GetUser, Stop);
        Assert.Equal(3, server.Requests.Count);
    }

    [Theory]
    [InlineData("{\"organization_id\":\"o\",\"project_id\":null,\"environment_id\":null}")]
    [InlineData("{\"organization_id\":\"o\",\"project_id\":\"p\",\"environment_id\":null}")]
    [InlineData("{\"organization_id\":\"o\"}")]
    public async Task The_key_of_a_project_or_an_organization_has_no_environment(string body)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var caller = To(server);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            caller.SendAsync(GetUser, Stop)
        );
        Assert.StartsWith("Users.GetAsync needs ", error.Message, StringComparison.Ordinal);
        Assert.Null((await caller.GetScopeAsync(Stop)).Environment);
        Assert.Equal([KeyScope], LinesOf(server));
    }

    [Theory]
    [InlineData(
        "{\"project_id\":\"p\",\"environment_id\":\"e\"}",
        "APIKeyScopeRead.organization_id is missing"
    )]
    [InlineData(
        "{\"organization_id\":\"o\",\"project_id\":1}",
        "APIKeyScopeRead.project_id must be a text"
    )]
    [InlineData("[]", "must be an object")]
    [InlineData("", ": the body is empty")]
    public async Task Refuses_a_reply_that_is_no_scope(string body, string problem)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var caller = To(server);
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            caller.GetScopeAsync(Stop)
        );
        Assert.Equal("GetScopeAsync", error.Operation);
        Assert.EndsWith(problem, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("a/b")]
    public async Task Refuses_a_wrong_key_before_it_asks_for_the_scope(string key)
    {
        using var server = new RawServer(ScopeReply);
        using var caller = To(server);
        var error = await Assert.ThrowsAsync<ArgumentException>(() =>
            caller.SendAsync(new Call(Routes.Users.Get, key), Stop)
        );
        Assert.StartsWith("Users.GetAsync: user_id ", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task A_given_scope_needs_no_request_and_a_view_can_have_another()
    {
        using var server = new RawServer(Empty);
        using var caller = To(server, scope: new Scope { Project = "p1", Environment = "e1" });
        using var other = caller.WithScope(new Scope { Project = "p2", Environment = "a b" });
        await other.SendAsync(GetUser, Stop);
        await caller.SendAsync(GetUser, Stop);
        Assert.Equal(
            [
                "GET /v2/facts/p2/a%20b/users/anna HTTP/1.1",
                "GET /v2/facts/p1/e1/users/anna HTTP/1.1",
            ],
            LinesOf(server)
        );
        Assert.Equal(1, server.Connections);
    }

    /// <summary>
    /// A new route with these keys must be either a call inside the scope, or here on purpose.
    /// </summary>
    [Fact]
    public void Only_calls_that_name_a_project_or_an_environment_are_outside_of_the_scope()
    {
        var outside = typeof(Routes)
            .GetNestedTypes()
            .SelectMany(service => service.GetFields())
            .Select(field => (Route)field.GetValue(null)!)
            .Where(route => !route.IsInScope)
            .Where(route => route.Template.Contains("{proj_id}", StringComparison.Ordinal))
            .Select(route => route.Operation.Split('.')[0])
            .Distinct();
        Assert.Equal(["ApiKeys", "Environments", "Projects"], outside.Order());
        Assert.False(Routes.ApiKeys.GetEnvironmentKey.IsInScope);
    }

    [Fact]
    public async Task Reads_a_page_that_is_a_list_or_an_object()
    {
        using var server = new RawServer(
            RawServer.Status(200, "[\"a\",\"b\"]"),
            RawServer.Status(200, "{\"data\":[\"c\"],\"total_count\":3,\"page_count\":2}"),
            RawServer.Status(200, "{\"data\":[]}")
        );
        using var caller = To(server, scope: new Scope { Project = "p", Environment = "e" });
        var call = new Call(Routes.Users.List);
        var options = new ListOptions { Page = 2, PerPage = 7 };
        var list = await caller.ListAsync(call, options, JsonInput.Text, Stop);
        var counted = await caller.ListAsync(call, null, JsonInput.Text, Stop);
        var last = await caller.ListAsync(call, null, JsonInput.Text, Stop);
        Assert.Equal(["a", "b"], list.Items);
        Assert.Equal((2, null), (list.Number, list.TotalCount));
        Assert.Equal(["c"], counted.Items);
        Assert.Equal((1, 3L), (counted.Number, counted.TotalCount));
        Assert.Empty(last.Items);
        Assert.Equal(
            [
                "GET /v2/facts/p/e/users?page=2&per_page=7 HTTP/1.1",
                "GET /v2/facts/p/e/users?page=1 HTTP/1.1",
                "GET /v2/facts/p/e/users?page=1 HTTP/1.1",
            ],
            LinesOf(server)
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_largest_size_of_the_route()
    {
        using var server = new RawServer(
            RawServer.Status(200, "[\"a\",\"b\"]"),
            RawServer.Status(200, "[\"c\"]"),
            RawServer.Status(200, "[]")
        );
        using var caller = To(server, scope: new Scope { Project = "p", Environment = "e" });
        var call = new Call(Routes.RoleAssignments.List);
        var items = caller.ListAllAsync(call, null, JsonInput.Text, cancellationToken: Stop);
        Assert.Equal(0, server.Connections);
        Assert.Equal(["a", "b", "c"], await items.ToListAsync(Stop));
        const string Path = "GET /v2/facts/p/e/role_assignments";
        Assert.Equal(
            [
                $"{Path}?page=1&per_page=1000 HTTP/1.1",
                $"{Path}?page=2&per_page=1000 HTTP/1.1",
                $"{Path}?page=3&per_page=1000 HTTP/1.1",
            ],
            LinesOf(server)
        );
    }

    [Theory]
    [InlineData("{\"data\":null}", ": page.data is null")]
    [InlineData("{\"items\":[]}", ": page.data is missing")]
    [InlineData("[1]", ": the body[] must be a text")]
    [InlineData("\"a\"", ": the body must be an object")]
    public async Task Refuses_a_reply_that_is_no_page(string body, string problem)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var caller = To(server, scope: new Scope { Project = "p", Environment = "e" });
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            caller.ListAsync(new Call(Routes.Users.List), null, JsonInput.Text, Stop)
        );
        Assert.EndsWith(problem, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reading_all_pages_refuses_a_wrong_key_at_once()
    {
        using var server = new RawServer(Empty);
        using var caller = To(server);
        var call = new Call(Routes.ResourceRoles.List, "..");
        Assert.Throws<ArgumentException>(() =>
            caller.ListAllAsync(call, null, JsonInput.Text, cancellationToken: Stop)
        );
    }

    private static Caller To(
        RawServer server,
        TimeSpan? limit = null,
        TimeProvider? time = null,
        Scope? scope = null
    )
    {
        var settings = new ClientSettings
        {
            Api = Endpoint.Api(server.Url, Calls.Key),
            Pdp = Endpoint.Pdp(server.Url, Calls.Key),
            Transport = Calls.NoWaits with
            {
                ApiLimit = limit ?? TimeSpan.FromSeconds(30),
                Time = time ?? TimeProvider.System,
            },
            Decisions = DecisionDefaults.OfTestDouble,
            Scope = scope,
        };
        return new Caller(settings, NullLogger.Instance);
    }

    /// <summary>Answers the request for the scope one way, and all others another way.</summary>
    private static RawServer.Answer Script(
        RawServer.Answer scope,
        RawServer.Answer? others = null
    ) =>
        (request, connection, stopped) =>
            (request.Line == KeyScope ? scope : others ?? Empty)(request, connection, stopped);

    private static RawServer.Answer After(Task wait, RawServer.Answer answer) =>
        async (request, connection, stopped) =>
        {
            await wait.WaitAsync(stopped);
            await answer(request, connection, stopped);
        };

    private static IEnumerable<string> LinesOf(RawServer server) =>
        server.Requests.Select(request => request.Line);
}
