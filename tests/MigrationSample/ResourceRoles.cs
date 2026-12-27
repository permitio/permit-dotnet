using PermitSDK.OpenAPI;
using PermitSDK.OpenAPI.Models;

namespace Documents;

/// <summary>Stops a role on a folder from giving a role on its documents.</summary>
public sealed class ResourceRoles(PermitClient api)
{
    public Task StopSharing(string role)
    {
        var rule = new DerivedRoleRuleDelete
        {
            Role = "owner",
            On_resource = "folder",
            Linked_by_relation = "parent",
        };
        return api.Delete_implicit_grantAsync( // DOTNET-2-70
            role,
            "document",
            "main",
            "production",
            rule
        );
    }
}
