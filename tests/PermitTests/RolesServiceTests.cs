using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class RolesServiceTests
{
    private const string Roles = "/v2/schema/p/e/roles";

    private static readonly string Role = Calls.SampleOf("RoleRead");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Role}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new RoleListOptions
        {
            Page = 2,
            PerPage = 5,
            Search = "a b",
            Attributes = new Dictionary<string, object?> { ["tier"] = "gold", ["level"] = 2 },
            IncludeTotalCount = true,
        };
        var page = await permit.Roles.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        const string Query = "search=a%20b&attr_tier=gold&attr_level=2&include_total_count=true";
        Assert.Equal(
            $"GET {Roles}?{Query}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Role},{Role}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new RoleListOptions { Search = "edit" };
        var roles = await permit.Roles.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, roles.Count);
        Assert.Equal(
            [
                $"GET {Roles}?search=edit&page=1&per_page=100 HTTP/1.1",
                $"GET {Roles}?search=edit&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refuses_a_blank_filter()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        RoleListOptions[] blank =
        [
            new() { Search = " " },
            new() { Attributes = new Dictionary<string, object?>() },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.Roles.ListAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Role));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("role", () =>
            permit.Roles.CreateAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("update", () =>
            permit.Roles.UpdateAsync("editor", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("permissions", () =>
            permit.Roles.AssignPermissionsAsync("editor", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("permissions", () =>
            permit.Roles.RemovePermissionsAsync("editor", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("roles", () =>
            permit.Roles.BulkReplaceAsync(null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Refuses_a_replacement_by_no_roles()
    {
        using var server = new RawServer(RawServer.Status(200, "{\"created\":[],\"updated\":[]}"));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentException>("roles", () =>
            permit.Roles.BulkReplaceAsync([], Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Creates_a_role()
    {
        using var server = new RawServer(RawServer.Status(200, Role));
        using var permit = Calls.ClientOf(server);
        var role = await permit.Roles.CreateAsync(
            new RoleCreate
            {
                Key = "editor",
                Name = "Editor",
                Permissions = ["document:edit"],
                ExtendedRoles = ["viewer"],
            },
            Stop
        );
        Assert.Equal("text", role.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Roles} HTTP/1.1", request.Line);
        Assert.Equal(
            "{\"extends\":[\"viewer\"],\"key\":\"editor\",\"name\":\"Editor\","
                + "\"permissions\":[\"document:edit\"]}",
            request.Body
        );
    }

    [Fact]
    public async Task Reads_a_role()
    {
        using var server = new RawServer(RawServer.Status(200, Role));
        using var permit = Calls.ClientOf(server);
        var role = await permit.Roles.GetAsync("a b", Stop);
        Assert.Equal("text", role.Key);
        Assert.Equal($"GET {Roles}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_a_role()
    {
        using var server = new RawServer(RawServer.Status(200, Role));
        using var permit = Calls.ClientOf(server);
        var update = new RoleUpdate { Name = "Editors", ClearDescription = true };
        var role = await permit.Roles.UpdateAsync("editor", update, Stop);
        Assert.Equal("text", role.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Roles}/editor HTTP/1.1", request.Line);
        Assert.Equal("{\"description\":null,\"name\":\"Editors\"}", request.Body);
    }

    [Fact]
    public async Task Deletes_a_role()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.Roles.DeleteAsync("editor", Stop);
        Assert.Equal($"DELETE {Roles}/editor HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Reads_the_roles_above_and_below()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"roles\":[{Role},{Role}]}}"),
            RawServer.Status(200, $"{{\"roles\":[{Role}]}}")
        );
        using var permit = Calls.ClientOf(server);
        Assert.Equal(2, (await permit.Roles.GetAncestorsAsync("editor", Stop)).Count);
        Assert.Equal("text", Assert.Single(await permit.Roles.GetDescendantsAsync("r", Stop)).Key);
        Assert.Equal(
            [$"GET {Roles}/editor/ancestors HTTP/1.1", $"GET {Roles}/r/descendants HTTP/1.1"],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Adds_and_removes_permissions()
    {
        using var server = new RawServer(RawServer.Status(200, Role));
        using var permit = Calls.ClientOf(server);
        var added = await permit.Roles.AssignPermissionsAsync(
            "editor",
            ["document:read", "document:edit"],
            Stop
        );
        var removed = await permit.Roles.RemovePermissionsAsync("viewer", ["document:edit"], Stop);
        Assert.Equal(("text", "text"), (added.Key, removed.Key));
        Assert.Equal(
            [
                $"POST {Roles}/editor/permissions HTTP/1.1",
                $"DELETE {Roles}/viewer/permissions HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
        Assert.Equal(
            [
                "{\"permissions\":[\"document:read\",\"document:edit\"]}",
                "{\"permissions\":[\"document:edit\"]}",
            ],
            server.Requests.Select(request => request.Body)
        );
    }

    [Fact]
    public async Task Creates_or_replaces_several_roles()
    {
        using var server = new RawServer(
            RawServer.Status(200, "{\"created\":[\"viewer\"],\"updated\":[\"document#editor\"]}")
        );
        using var permit = Calls.ClientOf(server);
        var result = await permit.Roles.BulkReplaceAsync(
            [
                new RoleCreateBulk { Key = "viewer", Name = "Viewer" },
                new RoleCreateBulk
                {
                    Key = "editor",
                    Name = "Editor",
                    Resource = "document",
                },
            ],
            Stop
        );
        Assert.Equal(["viewer"], result.Created);
        Assert.Equal(["document#editor"], result.Updated);
        var request = Assert.Single(server.Requests);
        Assert.Equal("PUT /v2/schema/p/e/bulk/roles HTTP/1.1", request.Line);
        Assert.Equal(
            "{\"operations\":[{\"key\":\"viewer\",\"name\":\"Viewer\"},"
                + "{\"key\":\"editor\",\"name\":\"Editor\",\"resource\":\"document\"}]}",
            request.Body
        );
    }
}
