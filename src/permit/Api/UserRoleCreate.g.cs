// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Users.AssignRoleAsync</c>.</summary>
public sealed record UserRoleCreate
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

    internal static void WriteJson(JsonOutput json, UserRoleCreate value)
    {
        var fields = json.Object("UserRoleCreate");
        fields.Optional("resource_instance", value.ResourceInstance, JsonOutput.Text);
        fields.Required("role", value.Role, JsonOutput.Text);
        fields.Optional("tenant", value.Tenant, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserRoleCreate")
            .Add("ResourceInstance", ResourceInstance)
            .Add("Role", Role)
            .Add("Tenant", Tenant)
            .ToString();
}
