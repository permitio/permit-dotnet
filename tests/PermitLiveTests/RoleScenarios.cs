using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>
/// Roles of an environment and of a resource, with their permissions and parents.
/// </summary>
public class RoleScenarios(LiveEnvironment live)
{
    [Fact]
    public async Task Roles()
    {
        const string Child = "role-child";
        await live.CreateResourceAsync("role-doc", "read", "write", "share");
        await live.CreateRoleAsync("role-base", "role-doc:read");
        var roles = live.Permit.Roles;
        var billable = new Dictionary<string, object?> { ["billable"] = true };
        var created = await roles.CreateAsync(
            new RoleCreate
            {
                Key = Child,
                Name = "Child",
                ExtendedRoles = ["role-base"],
                Attributes = billable,
            }
        );
        Assert.Equal(live.Id, created.EnvironmentId);
        Assert.Equal(created.Id, (await roles.GetAsync(Child)).Id);
        Assert.Equal(["role-base"], (await roles.GetAsync(created.Id)).ExtendedRoles);

        var search = await roles.ListAsync(new RoleListOptions { Search = Child });
        Assert.Equal(Child, Assert.Single(search.Items).Key);
        var paid = await roles.ListAsync(new RoleListOptions { Attributes = billable });
        Assert.Equal(Child, Assert.Single(paid.Items).Key);
        var all = await roles
            .ListAllAsync(new RoleListOptions { PerPage = 1 })
            .Select(role => role.Key)
            .ToListAsync();
        Assert.Contains("role-base", all);
        Assert.Contains(Child, all);
        Assert.Equal("role-base", Assert.Single(await roles.GetAncestorsAsync(Child)).Key);
        Assert.Equal(Child, Assert.Single(await roles.GetDescendantsAsync("role-base")).Key);

        var renamed = await roles.UpdateAsync(Child, new RoleUpdate { Name = "Kid" });
        Assert.Equal("Kid", renamed.Name);
        Assert.Equal(["role-base"], renamed.ExtendedRoles);
        string[] added = ["role-doc:share", "role-doc:write"];
        var assigned = await roles.AssignPermissionsAsync(Child, added);
        Assert.Equal(added, assigned.Permissions?.Order());
        var removed = await roles.RemovePermissionsAsync(Child, ["role-doc:write"]);
        Assert.Equal(["role-doc:share"], removed.Permissions);

        var result = await roles.BulkReplaceAsync([
            new RoleCreateBulk
            {
                Key = Child,
                Name = "Child",
                Permissions = ["role-doc:read"],
            },
            new RoleCreateBulk { Key = "role-new", Name = "New" },
        ]);
        Assert.Single(result.Created);
        Assert.Single(result.Updated);
        Assert.Equal(["role-doc:read"], (await roles.GetAsync(Child)).Permissions);
        await roles.DeleteAsync("role-new");
        await WaitUntilGoneAsync("the role", () => roles.GetAsync("role-new"));
    }

    [Fact]
    public async Task Resource_roles()
    {
        const string Document = "rrole-doc";
        await live.CreateResourceAsync(Document, "read", "write", "share");
        await live.CreateResourceRoleAsync(Document, "base", "read");
        var roles = live.Permit.ResourceRoles;
        var child = new ResourceRoleCreate
        {
            Key = "child",
            Name = "Child",
            ExtendedRoles = ["base"],
        };
        var created = await roles.CreateAsync(Document, child);
        Assert.Equal(created.Id, (await roles.GetAsync(Document, "child")).Id);
        Assert.Equal(2, (await roles.ListAsync(Document)).Items.Count);
        var paged = new ListOptions { PerPage = 1 };
        var all = await roles.ListAllAsync(Document, paged).Select(role => role.Key).ToListAsync();
        Assert.Equal(["base", "child"], all.Order());
        var ancestors = await roles.GetAncestorsAsync(Document, "child");
        Assert.Equal("base", Assert.Single(ancestors).Key);
        var descendants = await roles.GetDescendantsAsync(Document, "base");
        Assert.Equal("child", Assert.Single(descendants).Key);

        var update = new ResourceRoleUpdate { Permissions = ["write"] };
        var kept = await roles.UpdateAsync(Document, "child", update);
        Assert.Equal(["write"], ActionsOf(kept));
        Assert.Equal(["base"], kept.ExtendedRoles);
        var assigned = await roles.AssignPermissionsAsync(Document, "child", ["share"]);
        Assert.Equal(["share", "write"], ActionsOf(assigned));
        var removed = await roles.RemovePermissionsAsync(Document, "child", ["write"]);
        Assert.Equal(["share"], ActionsOf(removed));
        await roles.DeleteAsync(Document, "child");
        await WaitUntilGoneAsync("the role", () => roles.GetAsync(Document, "child"));
    }

    [Fact]
    public async Task Role_derivations()
    {
        const string Document = "derive-doc";
        await live.CreateResourceAsync("derive-folder", "read");
        await live.CreateResourceAsync(Document, "read");
        await live.CreateParentRelationAsync(Document, "derive-folder");
        await live.CreateResourceRoleAsync("derive-folder", "owner", "read");
        await live.CreateResourceRoleAsync(Document, "viewer", "read");
        var roles = live.Permit.ResourceRoles;
        var rule = await roles.CreateRoleDerivationAsync(
            Document,
            "viewer",
            new DerivedRoleRuleCreate
            {
                Role = "owner",
                OnResource = "derive-folder",
                LinkedByRelation = "parent",
            }
        );
        Assert.Equal(
            ("owner", "derive-folder", "parent"),
            (rule.Role, rule.OnResource, rule.LinkedByRelation)
        );
        await WaitForAsync(
            "The derivation",
            () => roles.GetAsync(Document, "viewer"),
            role => role.GrantedTo?.UsersWithRole.Count == 1
        );
        foreach (var restricted in new[] { true, false })
        {
            var conditions = await roles.UpdateRoleDerivationConditionsAsync(
                Document,
                "viewer",
                new RoleDerivationSettings { NoDirectRolesOnObject = restricted }
            );
            Assert.Equal(restricted, conditions.NoDirectRolesOnObject);
        }
        await roles.DeleteRoleDerivationAsync(
            Document,
            "viewer",
            new DerivedRoleRuleDelete
            {
                Role = "owner",
                OnResource = "derive-folder",
                LinkedByRelation = "parent",
            }
        );
        await WaitForAsync(
            "The end of the derivation",
            () => roles.GetAsync(Document, "viewer"),
            role => role.GrantedTo is null or { UsersWithRole.Count: 0 }
        );
    }

    /// <summary>
    /// The API names a permission of a resource role with or without its resource.
    /// </summary>
    private static IEnumerable<string> ActionsOf(ResourceRoleRead role) =>
        (role.Permissions ?? []).Select(permission => permission.Split(':')[^1]).Order();
}
