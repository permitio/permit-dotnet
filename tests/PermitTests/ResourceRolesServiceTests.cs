using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ResourceRolesServiceTests
{
    private const string Roles = "/v2/schema/p/e/resources/a%20b/roles";

    private static readonly string Role = Calls.SampleOf("ResourceRoleRead");

    private static readonly DerivedRoleRuleCreate Rule = new()
    {
        Role = "owner",
        OnResource = "folder",
        LinkedByRelation = "parent",
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Role}]"));
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 2, PerPage = 5 };
        var page = await permit.ResourceRoles.ListAsync("a b", options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal(2, page.Number);
        Assert.Equal(
            $"GET {Roles}?page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_from_the_given_one()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Role},{Role}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 2, PerPage = 5 };
        var roles = permit.ResourceRoles.ListAllAsync("a b", options, Stop);
        Assert.Equal(2, (await roles.ToListAsync(Stop)).Count);
        Assert.Equal(
            [$"GET {Roles}?page=2&per_page=5 HTTP/1.1", $"GET {Roles}?page=3&per_page=5 HTTP/1.1"],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Role));
        using var permit = Calls.ClientOf(server);
        var roles = permit.ResourceRoles;
        await Assert.ThrowsAsync<ArgumentNullException>("role", () =>
            roles.CreateAsync("document", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("update", () =>
            roles.UpdateAsync("document", "editor", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("permissions", () =>
            roles.AssignPermissionsAsync("document", "editor", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("permissions", () =>
            roles.RemovePermissionsAsync("document", "editor", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("rule", () =>
            roles.CreateRoleDerivationAsync("document", "editor", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("rule", () =>
            roles.DeleteRoleDerivationAsync("document", "editor", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("conditions", () =>
            roles.UpdateRoleDerivationConditionsAsync("document", "editor", null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Creates_a_role()
    {
        using var server = new RawServer(RawServer.Status(200, Role));
        using var permit = Calls.ClientOf(server);
        var role = await permit.ResourceRoles.CreateAsync(
            "a b",
            new ResourceRoleCreate
            {
                Key = "editor",
                Name = "Editor",
                Permissions = ["edit"],
                GrantedTo = new DerivedRoleBlockEdit { UsersWithRole = [Rule] },
            },
            Stop
        );
        Assert.Equal("text", role.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Roles} HTTP/1.1", request.Line);
        Assert.Equal(
            "{\"granted_to\":{\"users_with_role\":[{\"linked_by_relation\":\"parent\","
                + "\"on_resource\":\"folder\",\"role\":\"owner\"}]},"
                + "\"key\":\"editor\",\"name\":\"Editor\",\"permissions\":[\"edit\"]}",
            request.Body
        );
    }

    [Fact]
    public async Task Reads_a_role()
    {
        using var server = new RawServer(RawServer.Status(200, Role));
        using var permit = Calls.ClientOf(server);
        var role = await permit.ResourceRoles.GetAsync("a b", "c d", Stop);
        Assert.Equal("text", role.Key);
        Assert.Equal($"GET {Roles}/c%20d HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_a_role()
    {
        using var server = new RawServer(RawServer.Status(200, Role));
        using var permit = Calls.ClientOf(server);
        var update = new ResourceRoleUpdate { Name = "Editors", ClearGrantedTo = true };
        var role = await permit.ResourceRoles.UpdateAsync("a b", "editor", update, Stop);
        Assert.Equal("text", role.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Roles}/editor HTTP/1.1", request.Line);
        Assert.Equal("{\"granted_to\":null,\"name\":\"Editors\"}", request.Body);
    }

    [Fact]
    public async Task Deletes_a_role()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.ResourceRoles.DeleteAsync("a b", "editor", Stop);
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
        var above = await permit.ResourceRoles.GetAncestorsAsync("a b", "editor", Stop);
        var below = await permit.ResourceRoles.GetDescendantsAsync("a b", "viewer", Stop);
        Assert.Equal((2, 1), (above.Count, below.Count));
        Assert.Equal(
            [$"GET {Roles}/editor/ancestors HTTP/1.1", $"GET {Roles}/viewer/descendants HTTP/1.1"],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Adds_and_removes_permissions()
    {
        using var server = new RawServer(RawServer.Status(200, Role));
        using var permit = Calls.ClientOf(server);
        var roles = permit.ResourceRoles;
        var added = await roles.AssignPermissionsAsync("a b", "editor", ["read", "edit"], Stop);
        var removed = await roles.RemovePermissionsAsync("a b", "viewer", ["edit"], Stop);
        Assert.Equal(("text", "text"), (added.Key, removed.Key));
        Assert.Equal(
            [
                $"POST {Roles}/editor/permissions HTTP/1.1",
                $"DELETE {Roles}/viewer/permissions HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
        Assert.Equal(
            ["{\"permissions\":[\"read\",\"edit\"]}", "{\"permissions\":[\"edit\"]}"],
            server.Requests.Select(request => request.Body)
        );
    }

    [Fact]
    public async Task Creates_a_role_derivation()
    {
        using var server = new RawServer(
            RawServer.Status(200, Calls.SampleOf("DerivedRoleRuleRead"))
        );
        using var permit = Calls.ClientOf(server);
        var rule = await permit.ResourceRoles.CreateRoleDerivationAsync(
            "a b",
            "editor",
            Rule,
            Stop
        );
        Assert.Equal("text", rule.OnResource);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Roles}/editor/implicit_grants HTTP/1.1", request.Line);
        Assert.Equal(
            "{\"linked_by_relation\":\"parent\",\"on_resource\":\"folder\",\"role\":\"owner\"}",
            request.Body
        );
    }

    [Fact]
    public async Task Deletes_a_role_derivation()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        var rule = new DerivedRoleRuleDelete
        {
            Role = "owner",
            OnResource = "folder",
            LinkedByRelation = "parent",
        };
        await permit.ResourceRoles.DeleteRoleDerivationAsync("a b", "editor", rule, Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"DELETE {Roles}/editor/implicit_grants HTTP/1.1", request.Line);
        Assert.Equal(
            "{\"linked_by_relation\":\"parent\",\"on_resource\":\"folder\",\"role\":\"owner\"}",
            request.Body
        );
    }

    [Fact]
    public async Task Replaces_the_conditions_of_the_derivations()
    {
        const string Conditions = "{\"no_direct_roles_on_object\":true}";
        using var server = new RawServer(RawServer.Status(200, Conditions));
        using var permit = Calls.ClientOf(server);
        var conditions = await permit.ResourceRoles.UpdateRoleDerivationConditionsAsync(
            "a b",
            "editor",
            new RoleDerivationSettings { NoDirectRolesOnObject = true },
            Stop
        );
        Assert.True(conditions.NoDirectRolesOnObject);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PUT {Roles}/editor/implicit_grants/conditions HTTP/1.1", request.Line);
        Assert.Equal(Conditions, request.Body);
    }
}
