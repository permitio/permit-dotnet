using PermitSDK;
using PermitSDK.Api;

internal static class GroupsCalls
{
    public static async Task MakeAsync(GroupsService groups, CancellationToken stop)
    {
        GroupWithMembers assignedRoleToGroup = await groups.AssignRoleToGroupAsync(
            "support",
            new GroupAddRole
            {
                Role = "editor",
                Resource = "document",
                ResourceInstance = "report-7",
                Tenant = "acme",
            },
            stop
        );
        GroupWithMembers assignedUserToGroup = await groups.AssignUserToGroupAsync(
            "ada",
            "support",
            new GroupAssignUser { Tenant = "acme" },
            stop
        );
        GroupWithMembers created = await groups.CreateAsync(
            new GroupCreate { GroupInstanceKey = "support", GroupTenant = "acme" },
            stop
        );
        await groups.DeleteAsync("support", stop);
        GroupRead read = await groups.GetAsync("support", stop);
        GroupWithMembers joinedGroup = await groups.JoinGroupAsync(
            "support-emea",
            new GroupAssignment { GroupInstanceKey = "support" },
            stop
        );
        await groups.LeaveGroupAsync(
            "support-emea",
            new GroupAssignment { GroupInstanceKey = "support" },
            stop
        );
        IAsyncEnumerable<GroupRead> all = groups.ListAllAsync(new GroupListOptions(), stop);
        IAsyncEnumerable<GroupRead> allChildren = groups.ListAllChildrenAsync(
            "support",
            new ListOptions(),
            stop
        );
        IAsyncEnumerable<GroupRead> allParents = groups.ListAllParentsAsync(
            "support",
            new ListOptions(),
            stop
        );
        IAsyncEnumerable<GroupRoleRead> allRoles = groups.ListAllRolesAsync(
            "support",
            new ListOptions(),
            stop
        );
        IAsyncEnumerable<GroupUserRead> allUsers = groups.ListAllUsersAsync(
            "support",
            new ListOptions(),
            stop
        );
        Page<GroupRead> page = await groups.ListAsync(new GroupListOptions(), stop);
        Page<GroupRead> pageOfChildren = await groups.ListChildrenAsync(
            "support",
            new ListOptions(),
            stop
        );
        Page<GroupRead> pageOfParents = await groups.ListParentsAsync(
            "support",
            new ListOptions(),
            stop
        );
        Page<GroupRoleRead> pageOfRoles = await groups.ListRolesAsync(
            "support",
            new ListOptions(),
            stop
        );
        Page<GroupUserRead> pageOfUsers = await groups.ListUsersAsync(
            "support",
            new ListOptions(),
            stop
        );
        await groups.RemoveRoleFromGroupAsync(
            "support",
            new GroupAddRole
            {
                Role = "editor",
                Resource = "document",
                ResourceInstance = "report-7",
                Tenant = "acme",
            },
            stop
        );
        await groups.RemoveUserFromGroupAsync(
            "ada",
            "support",
            new GroupAssignUser { Tenant = "acme" },
            stop
        );
    }
}
