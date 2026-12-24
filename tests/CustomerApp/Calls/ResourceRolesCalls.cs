using PermitSDK;
using PermitSDK.Api;

internal static class ResourceRolesCalls
{
    public static async Task MakeAsync(ResourceRolesService resourceRoles, CancellationToken stop)
    {
        ResourceRoleRead assignedPermissions = await resourceRoles.AssignPermissionsAsync(
            "document",
            "editor",
            ["read"],
            stop
        );
        ResourceRoleRead created = await resourceRoles.CreateAsync(
            "document",
            new ResourceRoleCreate { Key = "editor", Name = "Editor" },
            stop
        );
        DerivedRoleRuleRead createdRoleDerivation = await resourceRoles.CreateRoleDerivationAsync(
            "document",
            "editor",
            new DerivedRoleRuleCreate
            {
                Role = "owner",
                OnResource = "folder",
                LinkedByRelation = "parent",
            },
            stop
        );
        await resourceRoles.DeleteAsync("document", "editor", stop);
        await resourceRoles.DeleteRoleDerivationAsync(
            "document",
            "editor",
            new DerivedRoleRuleDelete
            {
                Role = "owner",
                OnResource = "folder",
                LinkedByRelation = "parent",
            },
            stop
        );
        IReadOnlyList<ResourceRoleRead> readAncestors = await resourceRoles.GetAncestorsAsync(
            "document",
            "editor",
            stop
        );
        ResourceRoleRead read = await resourceRoles.GetAsync("document", "editor", stop);
        IReadOnlyList<ResourceRoleRead> readDescendants = await resourceRoles.GetDescendantsAsync(
            "document",
            "editor",
            stop
        );
        IAsyncEnumerable<ResourceRoleRead> all = resourceRoles.ListAllAsync(
            "document",
            new ListOptions(),
            stop
        );
        Page<ResourceRoleRead> page = await resourceRoles.ListAsync(
            "document",
            new ListOptions(),
            stop
        );
        ResourceRoleRead removedPermissions = await resourceRoles.RemovePermissionsAsync(
            "document",
            "editor",
            ["read"],
            stop
        );
        ResourceRoleRead updated = await resourceRoles.UpdateAsync(
            "document",
            "editor",
            new ResourceRoleUpdate { Name = "Editor" },
            stop
        );
        RoleDerivationSettings updatedRoleDerivationConditions =
            await resourceRoles.UpdateRoleDerivationConditionsAsync(
                "document",
                "editor",
                new RoleDerivationSettings(),
                stop
            );
    }
}
