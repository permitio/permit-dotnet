using PermitSDK;
using PermitSDK.Api;

internal static class RolesCalls
{
    public static async Task MakeAsync(RolesService roles, CancellationToken stop)
    {
        RoleRead assignedPermissions = await roles.AssignPermissionsAsync("editor", ["read"], stop);
        RoleCreateBulkOperationResult replacedInBulk = await roles.BulkReplaceAsync(
            [new RoleCreateBulk { Key = "editor", Name = "Editor" }],
            stop
        );
        RoleRead created = await roles.CreateAsync(
            new RoleCreate { Key = "editor", Name = "Editor" },
            stop
        );
        await roles.DeleteAsync("editor", stop);
        IReadOnlyList<RoleRead> readAncestors = await roles.GetAncestorsAsync("editor", stop);
        RoleRead read = await roles.GetAsync("editor", stop);
        IReadOnlyList<RoleRead> readDescendants = await roles.GetDescendantsAsync("editor", stop);
        IAsyncEnumerable<RoleRead> all = roles.ListAllAsync(new RoleListOptions(), stop);
        Page<RoleRead> page = await roles.ListAsync(new RoleListOptions(), stop);
        RoleRead removedPermissions = await roles.RemovePermissionsAsync("editor", ["read"], stop);
        RoleRead updated = await roles.UpdateAsync(
            "editor",
            new RoleUpdate { Name = "Editor" },
            stop
        );
    }
}
