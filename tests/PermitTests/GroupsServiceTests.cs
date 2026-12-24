using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class GroupsServiceTests
{
    private const string Groups = "/v2/schema/p/e/groups";
    private const string EditorJson =
        "{\"resource\":\"document\",\"resource_instance\":\"budget\",\"role\":\"editor\","
        + "\"tenant\":\"acme\"}";

    private static readonly string Group = Calls.SampleOf("GroupRead");
    private static readonly string Members = Calls.SampleOf("GroupWithMembers");
    private static readonly string Empty = PageOf("");
    private static readonly ListOptions SecondPage = new() { Page = 2, PerPage = 5 };
    private static readonly GroupAssignment Tier2 = new() { GroupInstanceKey = "tier 2" };
    private static readonly GroupAssignUser InAcme = new() { Tenant = "acme" };
    private static readonly GroupAddRole Editor = new()
    {
        Resource = "document",
        ResourceInstance = "budget",
        Role = "editor",
        Tenant = "acme",
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Creates_a_group()
    {
        using var server = new RawServer(RawServer.Status(200, Members));
        using var permit = Calls.ClientOf(server);
        var group = await permit.Groups.CreateAsync(
            new GroupCreate
            {
                GroupInstanceKey = "support",
                GroupResourceTypeKey = "team",
                GroupTenant = "acme",
            },
            Stop
        );
        Assert.Equal("text", group.GroupInstanceKey);
        const string Body =
            "{\"group_instance_key\":\"support\",\"group_resource_type_key\":\"team\","
            + "\"group_tenant\":\"acme\"}";
        AssertSent(server, $"POST {Groups}", Body);
    }

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(RawServer.Status(200, PageOf(Group)));
        using var permit = Calls.ClientOf(server);
        var options = new GroupListOptions
        {
            Page = 2,
            PerPage = 5,
            Tenant = "acme & co",
            Resource = "team",
            Search = "sup",
        };
        var page = await permit.Groups.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Id);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        const string Query = "tenant=acme%20%26%20co&resource=team&search=sup&page=2&per_page=5";
        AssertSent(server, $"GET {Groups}/direct?{Query}");
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, PageOf(Group)),
            RawServer.Status(200, Empty)
        );
        using var permit = Calls.ClientOf(server);
        var options = new GroupListOptions { Tenant = "acme" };
        Assert.Single(await permit.Groups.ListAllAsync(options, Stop).ToListAsync(Stop));
        AssertLines(
            server,
            $"GET {Groups}/direct?tenant=acme&page=1&per_page=100",
            $"GET {Groups}/direct?tenant=acme&page=2&per_page=100"
        );
    }

    [Fact]
    public async Task Refuses_a_blank_filter()
    {
        using var server = new RawServer(RawServer.Status(200, Empty));
        using var permit = Calls.ClientOf(server);
        GroupListOptions[] blank =
        [
            new() { Tenant = "" },
            new() { Resource = " " },
            new() { Search = " " },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.Groups.ListAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Reads_a_group()
    {
        using var server = new RawServer(RawServer.Status(200, Group));
        using var permit = Calls.ClientOf(server);
        var group = await permit.Groups.GetAsync("team:my support", Stop);
        Assert.Equal("text", group.Id);
        AssertSent(server, $"GET {Groups}/direct/team%3Amy%20support");
    }

    [Fact]
    public async Task Deletes_a_group()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.Groups.DeleteAsync("a b", Stop);
        AssertSent(server, $"DELETE {Groups}/a%20b");
    }

    [Fact]
    public async Task Assigns_and_removes_a_user()
    {
        using var server = new RawServer(RawServer.Status(200, Members), RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        var group = await permit.Groups.AssignUserToGroupAsync("john@x.com", "a b", InAcme, Stop);
        Assert.Equal(["text"], group.Users);
        await permit.Groups.RemoveUserFromGroupAsync("john@x.com", "a b", InAcme, Stop);
        const string Path = $"{Groups}/a%20b/users/john%40x.com";
        AssertLines(server, $"PUT {Path}", $"DELETE {Path}");
        Assert.All(server.Requests, sent => Assert.Equal("{\"tenant\":\"acme\"}", sent.Body));
    }

    [Fact]
    public async Task Assigns_and_removes_a_role()
    {
        using var server = new RawServer(RawServer.Status(200, Members), RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        var group = await permit.Groups.AssignRoleToGroupAsync("a b", Editor, Stop);
        Assert.Equal(["text"], group.AssignedRoles);
        await permit.Groups.RemoveRoleFromGroupAsync("a b", Editor, Stop);
        AssertLines(server, $"POST {Groups}/a%20b/roles", $"DELETE {Groups}/a%20b/roles");
        Assert.All(server.Requests, sent => Assert.Equal(EditorJson, sent.Body));
    }

    /// <summary>
    /// The tenant of an assignment is that of the group, and not one of the user or the object.
    /// </summary>
    [Fact]
    public async Task Assigns_in_the_tenant_of_the_group()
    {
        var support = Group.Replace(
            "\"group_tenant\":\"text\"",
            "\"group_tenant\":\"acme\"",
            StringComparison.Ordinal
        );
        using var server = new RawServer(
            RawServer.Status(200, support),
            RawServer.Status(200, Members)
        );
        using var permit = Calls.ClientOf(server);
        var group = await permit.Groups.GetAsync("team:support", Stop);
        var user = new GroupAssignUser { Tenant = group.GroupTenant };
        await permit.Groups.AssignUserToGroupAsync("john", "team:support", user, Stop);
        var role = Editor with { Tenant = group.GroupTenant };
        await permit.Groups.AssignRoleToGroupAsync("team:support", role, Stop);
        Assert.Equal(
            ["", "{\"tenant\":\"acme\"}", EditorJson],
            server.Requests.Select(request => request.Body)
        );
    }

    [Fact]
    public async Task Joins_and_leaves_a_group()
    {
        using var server = new RawServer(RawServer.Status(200, Members), RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        var member = await permit.Groups.JoinGroupAsync("a b", Tier2, Stop);
        Assert.Equal("text", member.GroupInstanceKey);
        await permit.Groups.LeaveGroupAsync("a b", Tier2, Stop);
        const string Path = $"{Groups}/a%20b/assign_group";
        AssertLines(server, $"PUT {Path}", $"DELETE {Path}");
        Assert.All(server.Requests, sent =>
            Assert.Equal("{\"group_instance_key\":\"tier 2\"}", sent.Body)
        );
    }

    [Fact]
    public async Task Lists_the_users() =>
        await AssertListsAsync(
            "users",
            Calls.SampleOf("GroupUserRead"),
            groups => groups.ListUsersAsync("a b", SecondPage, Stop),
            groups => groups.ListAllUsersAsync("a b", SecondPage, Stop)
        );

    [Fact]
    public async Task Lists_the_roles() =>
        await AssertListsAsync(
            "roles",
            Calls.SampleOf("GroupRoleRead"),
            groups => groups.ListRolesAsync("a b", SecondPage, Stop),
            groups => groups.ListAllRolesAsync("a b", SecondPage, Stop)
        );

    [Fact]
    public async Task Lists_the_children() =>
        await AssertListsAsync(
            "children",
            Group,
            groups => groups.ListChildrenAsync("a b", SecondPage, Stop),
            groups => groups.ListAllChildrenAsync("a b", SecondPage, Stop)
        );

    [Fact]
    public async Task Lists_the_parents() =>
        await AssertListsAsync(
            "parents",
            Group,
            groups => groups.ListParentsAsync("a b", SecondPage, Stop),
            groups => groups.ListAllParentsAsync("a b", SecondPage, Stop)
        );

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Members));
        using var permit = Calls.ClientOf(server);
        var groups = permit.Groups;
        (string Argument, Func<Task> Call)[] calls =
        [
            ("group", () => groups.CreateAsync(null!, Stop)),
            ("assignment", () => groups.AssignUserToGroupAsync("u", "g", null!, Stop)),
            ("assignment", () => groups.RemoveUserFromGroupAsync("u", "g", null!, Stop)),
            ("role", () => groups.AssignRoleToGroupAsync("g", null!, Stop)),
            ("role", () => groups.RemoveRoleFromGroupAsync("g", null!, Stop)),
            ("group", () => groups.JoinGroupAsync("m", null!, Stop)),
            ("group", () => groups.LeaveGroupAsync("m", null!, Stop)),
        ];
        foreach (var (argument, call) in calls)
        {
            await Assert.ThrowsAsync<ArgumentNullException>(argument, call);
        }
        Assert.Equal(0, server.Connections);
    }

    private static string PageOf(string item) => $"{{\"data\":[{item}],\"total_count\":7}}";

    private static void AssertSent(RawServer server, string methodAndPath, string body = "")
    {
        AssertLines(server, methodAndPath);
        Assert.Equal(body, server.Requests[0].Body);
    }

    private static void AssertLines(RawServer server, params string[] methodsAndPaths) =>
        Assert.Equal(
            methodsAndPaths.Select(line => $"{line} HTTP/1.1"),
            server.Requests.Select(request => request.Line)
        );

    /// <summary>
    /// Checks a list of one group: one page of it, and then all from that page on.
    /// </summary>
    private static async Task AssertListsAsync<T>(
        string list,
        string item,
        Func<GroupsService, Task<Page<T>>> readPage,
        Func<GroupsService, IAsyncEnumerable<T>> readAll
    )
    {
        using var server = new RawServer(
            RawServer.Status(200, PageOf(item)),
            RawServer.Status(200, PageOf(item)),
            RawServer.Status(200, Empty)
        );
        using var permit = Calls.ClientOf(server);
        var page = await readPage(permit.Groups);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        Assert.Equal(page.Items, await readAll(permit.Groups).ToListAsync(Stop));
        Assert.Single(page.Items);
        AssertLines(
            server,
            $"GET {Groups}/a%20b/{list}?page=2&per_page=5",
            $"GET {Groups}/a%20b/{list}?page=2&per_page=5",
            $"GET {Groups}/a%20b/{list}?page=3&per_page=5"
        );
    }
}
