// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.Groups.AssignRoleToGroupAsync</c> or
/// <c>permit.Groups.RemoveRoleFromGroupAsync</c>.
/// </summary>
public sealed record GroupAddRole
{
    /// <summary>The resource key or id that the role belongs to.</summary>
    public required string Resource { get; init; }

    /// <summary>The key of the resource instance that the role is for, not its ID.</summary>
    public required string ResourceInstance { get; init; }

    /// <summary>The role key or id that will be assigned to the group.</summary>
    public required string Role { get; init; }

    /// <summary>
    /// The group's tenant, by key or id. Not used: assigning or removing the role always acts in
    /// the group's own tenant, whatever this field says.
    /// </summary>
    public required string Tenant { get; init; }

    internal static void WriteJson(JsonOutput json, GroupAddRole value)
    {
        var fields = json.Object("GroupAddRole");
        fields.Required("resource", value.Resource, JsonOutput.Text);
        fields.Required("resource_instance", value.ResourceInstance, JsonOutput.Text);
        fields.Required("role", value.Role, JsonOutput.Text);
        fields.Required("tenant", value.Tenant, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("GroupAddRole")
            .Add("Resource", Resource)
            .Add("ResourceInstance", ResourceInstance)
            .Add("Role", Role)
            .Add("Tenant", Tenant)
            .ToString();
}
