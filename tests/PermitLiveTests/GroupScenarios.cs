using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>Groups with their users, roles and other groups.</summary>
public class GroupScenarios(LiveEnvironment live)
{
    private static readonly ListOptions OneOnAPage = new() { PerPage = 1 };

    [Fact]
    public async Task Members()
    {
        const string Support = "group-support";
        await live.CreateTenantAsync("group-tenant");
        await live.CreateTenantAsync("group-other-tenant");
        await live.CreateUserAsync("group-ann");
        await live.CreateUserAsync("group-bob");
        await CreateAsync(Support, "group-tenant");
        await CreateAsync("group-other", "group-other-tenant");
        var groups = live.Permit.Groups;

        var group = await groups.GetAsync(Support);
        Assert.Equal("group-tenant", group.GroupTenant);
        var options = new GroupListOptions { Tenant = "group-tenant" };
        Assert.Equal([group], (await groups.ListAsync(options)).Items);
        Assert.Equal([group], await groups.ListAllAsync(options).ToListAsync());

        var inTenant = new GroupAssignUser { Tenant = "group-tenant" };
        await groups.AssignUserToGroupAsync("group-ann", Support, inTenant);
        await groups.AssignUserToGroupAsync("group-bob", Support, inTenant);
        Assert.Single((await groups.ListUsersAsync(Support, OneOnAPage)).Items);
        await WaitForUsersAsync("group-ann", "group-bob");
        await groups.RemoveUserFromGroupAsync("group-ann", Support, inTenant);
        await WaitForUsersAsync("group-bob");
        await groups.DeleteAsync(Support);
        await WaitUntilGoneAsync("the group", () => groups.GetAsync(Support));

        Task WaitForUsersAsync(params string[] users) =>
            WaitForAsync(
                "The change of the members",
                async () =>
                    await groups
                        .ListAllUsersAsync(Support, OneOnAPage)
                        .Select(user => user.Key)
                        .ToListAsync(),
                users
            );
    }

    [Fact]
    public async Task Roles_and_nested_groups()
    {
        const string Parent = "nest-parent";
        const string Child = "nest-child";
        await live.CreateResourceAsync("nest-doc", "read");
        await live.CreateResourceRoleAsync("nest-doc", "editor", "read");
        await live.CreateTenantAsync("nest-tenant");
        await live.CreateInstanceAsync("nest-doc", "budget", "nest-tenant");
        await CreateAsync(Parent, "nest-tenant");
        await CreateAsync(Child, "nest-tenant");
        var groups = live.Permit.Groups;

        var editor = new GroupAddRole
        {
            Role = "editor",
            Resource = "nest-doc",
            ResourceInstance = "budget",
            Tenant = "nest-tenant",
        };
        var withRole = await groups.AssignRoleToGroupAsync(Parent, editor);
        Assert.Equal(Parent, withRole.GroupInstanceKey);
        Assert.Equal("editor", Assert.Single((await groups.ListRolesAsync(Parent)).Items).Key);
        var roles = await groups.ListAllRolesAsync(Parent, OneOnAPage).ToListAsync();
        Assert.Equal("nest-doc", Assert.Single(roles).Resource.Key);

        var nested = new GroupAssignment { GroupInstanceKey = Child };
        await groups.JoinGroupAsync(Parent, nested);
        AssertIs(Child, (await groups.ListChildrenAsync(Parent)).Items);
        AssertIs(Child, await groups.ListAllChildrenAsync(Parent, OneOnAPage).ToListAsync());
        AssertIs(Parent, (await groups.ListParentsAsync(Child)).Items);
        AssertIs(Parent, await groups.ListAllParentsAsync(Child, OneOnAPage).ToListAsync());

        await groups.LeaveGroupAsync(Parent, nested);
        await WaitForAsync(
            "The end of the nesting",
            () => groups.ListChildrenAsync(Parent),
            page => page.Items.Count == 0
        );
        await groups.RemoveRoleFromGroupAsync(Parent, editor);
        await WaitForAsync(
            "The end of the role",
            () => groups.ListRolesAsync(Parent),
            page => page.Items.Count == 0
        );
    }

    private static void AssertIs(string key, IEnumerable<GroupRead> groups) =>
        Assert.Equal(key, Assert.Single(groups).GroupInstanceKey);

    private async Task CreateAsync(string key, string tenant)
    {
        var group = new GroupCreate { GroupInstanceKey = key, GroupTenant = tenant };
        var created = await live.Permit.Groups.CreateAsync(group);
        Assert.Equal((key, tenant), (created.GroupInstanceKey, created.GroupTenant));
    }
}
