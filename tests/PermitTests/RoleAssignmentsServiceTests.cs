using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class RoleAssignmentsServiceTests
{
    private const string Assignments = "/v2/facts/p/e/role_assignments";
    private const string InTenant = """{"role":"admin","tenant":"t","user":"ann"}""";
    private const string OnInstance =
        """{"resource_instance":"document:d","role":"editor","user":"bob"}""";

    private static readonly string Assignment = Calls.SampleOf("RoleAssignmentRead");
    private static readonly string Detailed = Calls.SampleOf("RoleAssignmentDetailedRead");

    private static readonly RoleAssignmentCreate[] ToAssign =
    [
        new()
        {
            User = "ann",
            Role = "admin",
            Tenant = "t",
        },
        new()
        {
            User = "bob",
            Role = "editor",
            ResourceInstance = "document:d",
        },
    ];

    private static readonly RoleAssignmentRemove[] ToRemove =
    [
        new()
        {
            User = "ann",
            Role = "admin",
            Tenant = "t",
        },
    ];

    /// <summary>Options with a value for each filter, and what the API gets for them.</summary>
    private static readonly RoleAssignmentListOptions Filters = new()
    {
        Users = ["ann", "c&d"],
        Roles = ["editor", "admin"],
        Tenants = ["t", "t2"],
        Resource = "document",
        ResourceInstance = "document:d",
        IncludeTotalCount = true,
    };

    private const string FilterQuery =
        "user=ann&user=c%26d&role=editor&role=admin&tenant=t&tenant=t2&resource=document"
        + "&resource_instance=document%3Ad";

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Assignment}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = Filters with { Page = 2, PerPage = 5 };
        var page = await permit.RoleAssignments.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Role);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Assignments}?{FilterQuery}&include_total_count=true&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Assignment},{Assignment}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = Filters with { IncludeTotalCount = false };
        var all = await permit.RoleAssignments.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, all.Count);
        Assert.Equal(
            [
                $"GET {Assignments}?{FilterQuery}&page=1&per_page=1000 HTTP/1.1",
                $"GET {Assignments}?{FilterQuery}&page=2&per_page=1000 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    /// <summary>The API always counts this list, and has no parameter to ask for it.</summary>
    [Fact]
    public async Task Reads_a_page_with_details()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Detailed}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = Filters with { Page = 2, PerPage = 5 };
        var page = await permit.RoleAssignments.ListDetailedAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).User.Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Assignments}/detailed?{FilterQuery}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    /// <summary>The API counts assignments that it leaves out, so a page can be empty.</summary>
    [Fact]
    public async Task Reads_all_pages_with_details_past_an_empty_one()
    {
        using var server = new RawServer(
            RawServer.Status(200, "{\"data\":[],\"total_count\":3}"),
            RawServer.Status(200, $"{{\"data\":[{Detailed}],\"total_count\":3}}"),
            RawServer.Status(200, "{\"data\":[],\"total_count\":3}")
        );
        using var permit = Calls.ClientOf(server);
        var options = Filters with { PerPage = 2 };
        var all = await permit
            .RoleAssignments.ListAllDetailedAsync(options, Stop)
            .ToListAsync(Stop);
        Assert.Equal("text", Assert.Single(all).Role.Key);
        Assert.Equal(
            Enumerable
                .Range(1, 3)
                .Select(page =>
                    $"GET {Assignments}/detailed?{FilterQuery}&page={page}&per_page=2 HTTP/1.1"
                ),
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refuses_a_filter_that_is_blank_or_empty()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        RoleAssignmentListOptions[] blank =
        [
            new() { Users = [] },
            new() { Users = ["ann", ""] },
            new() { Roles = [] },
            new() { Roles = [" "] },
            new() { Tenants = [] },
            new() { Tenants = [null!] },
            new() { Resource = " " },
            new() { ResourceInstance = "" },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.RoleAssignments.ListAsync(options, Stop)
            );
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.RoleAssignments.ListDetailedAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public void The_options_print_the_values_of_each_filter() =>
        Assert.Equal(
            "RoleAssignmentListOptions { Page = 1, PerPage = 5, Users = [ann, c&d],"
                + " Roles = [editor, admin], Tenants = [t, t2], Resource = document,"
                + " ResourceInstance = document:d, IncludeTotalCount = True }",
            (Filters with { PerPage = 5 }).ToString()
        );

    [Fact]
    public async Task Assigns_a_role()
    {
        using var server = new RawServer(RawServer.Status(201, Assignment));
        using var permit = Calls.ClientOf(server);
        var assignment = await permit.RoleAssignments.AssignAsync(ToAssign[1], Stop);
        Assert.Equal("text", assignment.Role);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Assignments} HTTP/1.1", request.Line);
        Assert.Equal(OnInstance, request.Body);
    }

    /// <summary>
    /// The API refuses to add a user to a tenant twice, so that the caller would see a conflict of
    /// the call with itself.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Assigns_a_role_again_after_a_failure_but_adds_to_a_tenant_once(bool viaPdp)
    {
        using var server = new RawServer(
            RawServer.Status(500),
            RawServer.Status(201, Assignment),
            RawServer.Status(500)
        );
        using var permit = Calls.ClientOf(server, viaPdp);
        await permit.RoleAssignments.AssignAsync(ToAssign[0], Stop);
        Assert.Equal(2, server.Requests.Count);
        var member = ToAssign[0] with { Role = "__role_tenant_association" };
        await Assert.ThrowsAsync<PermitServerException>(() =>
            permit.RoleAssignments.AssignAsync(member, Stop)
        );
        Assert.Equal(3, server.Requests.Count);
    }

    [Fact]
    public async Task Waits_until_the_pdp_has_the_role()
    {
        using var server = new RawServer(RawServer.Status(200, Assignment));
        using var permit = Calls.ClientOf(server, factsViaPdp: true);
        var waiting = permit.RoleAssignments.WithWaitForSync(
            TimeSpan.FromSeconds(3),
            SyncPolicy.Fail
        );
        await waiting.AssignAsync(ToAssign[0], Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST /facts/role_assignments HTTP/1.1", request.Line);
        Assert.Equal("3", request.Header("X-Wait-Timeout"));
        Assert.Equal("fail", request.Header("X-Timeout-Policy"));
    }

    [Fact]
    public async Task Removes_a_role()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.RoleAssignments.UnassignAsync(ToRemove[0], Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"DELETE {Assignments} HTTP/1.1", request.Line);
        Assert.Equal(InTenant, request.Body);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("fail", "?missing_user_policy=fail")]
    [InlineData("ignore", "?missing_user_policy=ignore")]
    [InlineData("create", "?missing_user_policy=create")]
    public async Task Assigns_roles_in_bulk(string? missingUsers, string query)
    {
        using var server = new RawServer(RawServer.Status(200, "{\"assignments_created\":2}"));
        using var permit = Calls.ClientOf(server);
        MissingUserPolicy? policy = missingUsers is null ? null : new(missingUsers);
        var report = await permit.RoleAssignments.BulkAssignAsync(ToAssign, policy, Stop);
        Assert.Equal(2, report.AssignmentsCreated);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Assignments}/bulk{query} HTTP/1.1", request.Line);
        Assert.Equal($"[{InTenant},{OnInstance}]", request.Body);
    }

    [Fact]
    public async Task Removes_roles_in_bulk()
    {
        using var server = new RawServer(RawServer.Status(200, "{\"assignments_removed\":1}"));
        using var permit = Calls.ClientOf(server);
        var report = await permit.RoleAssignments.BulkUnassignAsync(ToRemove, Stop);
        Assert.Equal(1, report.AssignmentsRemoved);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"DELETE {Assignments}/bulk HTTP/1.1", request.Line);
        Assert.Equal($"[{InTenant}]", request.Body);
    }

    [Fact]
    public async Task Refuses_a_missing_body_and_an_empty_bulk_call()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("assignment", () =>
            permit.RoleAssignments.AssignAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>("assignments", () =>
            permit.RoleAssignments.BulkAssignAsync([], cancellationToken: Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>("assignments", () =>
            permit.RoleAssignments.BulkUnassignAsync([], Stop)
        );
        var error = await Assert.ThrowsAsync<ArgumentException>(() =>
            permit.RoleAssignments.BulkAssignAsync([null!], cancellationToken: Stop)
        );
        Assert.Equal("the body holds null.", error.Message);
        Assert.Equal(0, server.Connections);
    }
}
