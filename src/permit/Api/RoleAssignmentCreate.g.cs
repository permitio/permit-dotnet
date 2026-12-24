// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.RoleAssignments.AssignAsync</c> or
/// <c>permit.RoleAssignments.BulkAssignAsync</c>.
/// </summary>
public sealed record RoleAssignmentCreate
{
    /// <summary>
    /// The resource instance the role is associated with (accepts either the resource instance id
    /// or key using this format resource_type:resource_instance). The resource instance will be
    /// implicitly created if the tenant parameter is specified and the resource instance does not
    /// exist.
    /// </summary>
    public string? ResourceInstance { get; init; }

    /// <summary>
    /// The role that will be assigned (accepts either the role id or the role key).
    /// </summary>
    public required string Role { get; init; }

    /// <summary>
    /// The tenant the role is associated with (accepts either the tenant id or the tenant key).
    /// </summary>
    public string? Tenant { get; init; }

    /// <summary>
    /// The user the role will be assigned to (accepts either the user id or the user key).
    /// </summary>
    public required string User { get; init; }

    internal static void WriteJson(JsonOutput json, RoleAssignmentCreate value)
    {
        var fields = json.Object("RoleAssignmentCreate");
        fields.Optional("resource_instance", value.ResourceInstance, JsonOutput.Text);
        fields.Required("role", value.Role, JsonOutput.Text);
        fields.Optional("tenant", value.Tenant, JsonOutput.Text);
        fields.Required("user", value.User, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RoleAssignmentCreate")
            .Add("ResourceInstance", ResourceInstance)
            .Add("Role", Role)
            .Add("Tenant", Tenant)
            .Add("User", User)
            .ToString();
}
