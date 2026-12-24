using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class PolicyGuardsServiceTests
{
    private const string Scopes = "/v2/policy_guards/scopes";
    private const string ProjectJson = "{\"project_id\":\"p1\"}";

    private static readonly string Scope = Calls.SampleOf("PolicyGuardScopeRead");
    private static readonly string Rule = Calls.SampleOf("PolicyGuardRuleRead");
    private static readonly string Done = Calls.SampleOf("TaskResultPolicyGuardScopeRead");
    private static readonly ListOptions SecondPage = new() { Page = 2, PerPage = 5 };
    private static readonly PolicyGuardScopeAssociate Project = new() { ProjectId = "p1" };
    private static readonly PolicyGuardRuleCreate ViewersRead = new()
    {
        ResourceKey = "document",
        ActionKey = "read",
        IsAllowed = true,
        RoleKey = "viewer",
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Creates_a_scope_with_its_projects()
    {
        using var server = new RawServer(RawServer.Status(200, Scope));
        using var permit = Calls.ClientOf(server);
        var scope = await permit.PolicyGuards.CreateScopeAsync(
            new PolicyGuardScopeCreate
            {
                Key = "main",
                PolicyGuardScopeDetails = [new PolicyGuardScopeDetailCreate { ProjectId = "p1" }],
            },
            Stop
        );
        Assert.Equal("text", scope.Key);
        const string Body =
            "{\"key\":\"main\",\"policy_guard_scope_details\":[{\"project_id\":\"p1\"}]}";
        AssertSent(server, $"POST {Scopes}", Body);
    }

    [Fact]
    public async Task Reads_and_deletes_a_scope()
    {
        using var server = new RawServer(RawServer.Status(200, Scope), RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        var scope = await permit.PolicyGuards.GetScopeAsync("a b", Stop);
        Assert.Equal("text", Assert.Single(scope.PolicyGuardScopeDetails!).ProjectId);
        await permit.PolicyGuards.DeleteScopeAsync("a b", Stop);
        AssertLines(server, $"GET {Scopes}/a%20b", $"DELETE {Scopes}/a%20b");
    }

    [Fact]
    public async Task Lists_the_scopes() =>
        await AssertListsAsync(
            Scopes,
            Scope,
            guards => guards.ListScopesAsync(SecondPage, Stop),
            guards => guards.ListAllScopesAsync(SecondPage, Stop)
        );

    [Fact]
    public async Task Lists_the_rules_of_a_scope() =>
        await AssertListsAsync(
            $"{Scopes}/a%20b/rules",
            Rule,
            guards => guards.ListRulesAsync("a b", SecondPage, Stop),
            guards => guards.ListAllRulesAsync("a b", SecondPage, Stop)
        );

    [Fact]
    public async Task Adds_a_project()
    {
        using var server = new RawServer(RawServer.Status(200, Done));
        using var permit = Calls.ClientOf(server);
        var wait = TimeSpan.FromSeconds(5);
        var task = await permit.PolicyGuards.AssociateProjectAsync("a b", Project, wait, Stop);
        Assert.Equal("text", task.Result?.Key);
        AssertSent(server, $"POST {Scopes}/a%20b/associate?wait=5", ProjectJson);
    }

    [Fact]
    public async Task Removes_a_project()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.PolicyGuards.DisassociateProjectAsync("a b", Project, Stop);
        AssertSent(server, $"DELETE {Scopes}/a%20b/disassociate", ProjectJson);
    }

    [Fact]
    public async Task Creates_a_rule()
    {
        using var server = new RawServer(RawServer.Status(200, Done));
        using var permit = Calls.ClientOf(server);
        var wait = TimeSpan.FromMilliseconds(1500);
        var task = await permit.PolicyGuards.CreateRuleAsync("a b", ViewersRead, wait, Stop);
        Assert.Equal("text", task.TaskId);
        const string Body =
            "{\"action_key\":\"read\",\"is_allowed\":true,\"resource_key\":\"document\","
            + "\"role_key\":\"viewer\"}";
        AssertSent(server, $"POST {Scopes}/a%20b/rules?wait=1.5", Body);
    }

    [Fact]
    public async Task Deletes_a_rule()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        var rule = new PolicyGuardRuleItem
        {
            ResourceKey = "document",
            ActionKey = "read",
            UserSet = new PolicyGuardConditionSet
            {
                Key = "staff",
                Attribute = "team",
                Operator = "equals",
                Value = "support",
            },
        };
        await permit.PolicyGuards.DeleteRuleAsync("a b", rule, Stop);
        const string Body =
            "{\"action_key\":\"read\",\"resource_key\":\"document\",\"user_set\":"
            + "{\"attribute\":\"team\",\"key\":\"staff\",\"operator\":\"equals\","
            + "\"value\":\"support\"}}";
        AssertSent(server, $"DELETE {Scopes}/a%20b/rules", Body);
    }

    [Theory]
    [InlineData("processing", null)]
    [InlineData("failure", "No such project")]
    public async Task Returns_a_task_that_has_no_result(string status, string? message)
    {
        var error = message is null
            ? "null"
            : "{\"id\":\"e\",\"title\":\"Failed\",\"error_code\":\"UNEXPECTED_ERROR\","
                + $"\"message\":\"{message}\"}}";
        using var server = new RawServer(
            RawServer.Status(
                200,
                $"{{\"task_id\":\"t\",\"status\":\"{status}\",\"result\":null,\"error\":{error}}}"
            )
        );
        using var permit = Calls.ClientOf(server);
        var guards = permit.PolicyGuards;
        TaskResultPolicyGuardScopeRead[] tasks =
        [
            await guards.AssociateProjectAsync("s", Project, TimeSpan.Zero, Stop),
            await guards.CreateRuleAsync("s", ViewersRead, TimeSpan.Zero, Stop),
        ];
        foreach (var task in tasks)
        {
            Assert.Equal(new TaskResultStatus(status), task.Status);
            Assert.Null(task.Result);
            Assert.Equal(message, task.Error?.Message);
        }
        AssertLines(server, $"POST {Scopes}/s/associate", $"POST {Scopes}/s/rules");
    }

    [Fact]
    public async Task Refuses_a_missing_body_and_a_wait_that_is_too_long()
    {
        using var server = new RawServer(RawServer.Status(200, Done));
        using var permit = Calls.ClientOf(server);
        var guards = permit.PolicyGuards;
        var wait = TimeSpan.Zero;
        (string Argument, Func<Task> Call)[] missing =
        [
            ("scope", () => guards.CreateScopeAsync(null!, Stop)),
            ("project", () => guards.AssociateProjectAsync("s", null!, wait, Stop)),
            ("project", () => guards.DisassociateProjectAsync("s", null!, Stop)),
            ("rule", () => guards.CreateRuleAsync("s", null!, wait, Stop)),
            ("rule", () => guards.DeleteRuleAsync("s", null!, Stop)),
        ];
        foreach (var (argument, call) in missing)
        {
            await Assert.ThrowsAsync<ArgumentNullException>(argument, call);
        }
        wait = TimeSpan.FromSeconds(61);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>("wait", () =>
            guards.AssociateProjectAsync("s", Project, wait, Stop)
        );
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>("wait", () =>
            guards.CreateRuleAsync("s", ViewersRead, wait, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    private static void AssertSent(RawServer server, string methodAndPath, string body)
    {
        AssertLines(server, methodAndPath);
        Assert.Equal(body, server.Requests[0].Body);
    }

    private static void AssertLines(RawServer server, params string[] methodsAndPaths) =>
        Assert.Equal(
            methodsAndPaths.Select(line => $"{line} HTTP/1.1"),
            server.Requests.Select(request => request.Line)
        );

    /// <summary>Checks a list: one page of it, and then all from that page on.</summary>
    private static async Task AssertListsAsync<T>(
        string path,
        string item,
        Func<PolicyGuardsService, Task<Page<T>>> readPage,
        Func<PolicyGuardsService, IAsyncEnumerable<T>> readAll
    )
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{item}]"),
            RawServer.Status(200, $"[{item}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var page = await readPage(permit.PolicyGuards);
        var all = await readAll(permit.PolicyGuards).ToListAsync(Stop);
        Assert.Equal((2, 1, 1), (page.Number, page.Items.Count, all.Count));
        AssertLines(
            server,
            $"GET {path}?page=2&per_page=5",
            $"GET {path}?page=2&per_page=5",
            $"GET {path}?page=3&per_page=5"
        );
    }
}
