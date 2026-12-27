// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="AccessRequestUserCreate"/>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record AccessRequestCreateDetails
{
    /// <summary>Resource id or key that the user is requesting access to.</summary>
    public string? Resource { get; init; }

    /// <summary>Resource instance id or key that the user is requesting access to.</summary>
    public string? ResourceInstance { get; init; }

    /// <summary>Role id or key that the user is requesting access to.</summary>
    public required string Role { get; init; }

    /// <summary>Tenant id or key that the user is requesting access to.</summary>
    public required string Tenant { get; init; }

    internal static void WriteJson(JsonOutput json, AccessRequestCreateDetails value)
    {
        var fields = json.Object("AccessRequestCreateDetails");
        fields.Optional("resource", value.Resource, JsonOutput.Text);
        fields.Optional("resource_instance", value.ResourceInstance, JsonOutput.Text);
        fields.Required("role", value.Role, JsonOutput.Text);
        fields.Required("tenant", value.Tenant, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AccessRequestCreateDetails")
            .Add("Resource", Resource)
            .Add("ResourceInstance", ResourceInstance)
            .Add("Role", Role)
            .Add("Tenant", Tenant)
            .ToString();
}
