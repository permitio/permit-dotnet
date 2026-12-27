using PermitSDK;
using PermitSDK.Api;

internal static class UsersCalls
{
    public static async Task MakeAsync(UsersService users, CancellationToken stop)
    {
        RoleAssignmentRead assignedRole = await users.AssignRoleAsync(
            "ada",
            new UserRoleCreate { Role = "editor", Tenant = "acme" },
            stop
        );
        await users.BulkCreateAsync(
            [new UserCreate { Key = "ada", Email = "ada@example.com" }],
            stop
        );
        await users.BulkDeleteAsync(["ada"], stop);
        await users.BulkReplaceAsync(
            [new UserCreate { Key = "ada", Email = "ada@example.com" }],
            stop
        );
        UserRead created = await users.CreateAsync(
            new UserCreate { Key = "ada", Email = "ada@example.com" },
            stop
        );
        await users.DeleteAsync("ada", stop);
        UserRead read = await users.GetAsync("ada", stop);
        IAsyncEnumerable<RoleAssignmentRead> allAssignedRoles = users.ListAllAssignedRolesAsync(
            "ada",
            "acme",
            stop
        );
        IAsyncEnumerable<UserRead> all = users.ListAllAsync(new UserListOptions(), stop);
        Page<UserRead> page = await users.ListAsync(new UserListOptions(), stop);
        UserSyncResult synced = await users.SyncAsync(
            new UserCreate { Key = "ada", Email = "ada@example.com" },
            stop
        );
        await users.UnassignRoleAsync(
            "ada",
            new UserRoleRemove { Role = "editor", Tenant = "acme" },
            stop
        );
        UserRead updated = await users.UpdateAsync(
            "ada",
            new UserUpdate { Email = "ada@example.com" },
            stop
        );
        UsersService waiting = users.WithWaitForSync(TimeSpan.FromSeconds(10), SyncPolicy.Fail);
    }
}
