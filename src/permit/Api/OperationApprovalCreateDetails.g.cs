// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="OperationApprovalUserCreate"/>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record OperationApprovalCreateDetails
{
    /// <summary>Resource id or key that the user is requesting operation approval for.</summary>
    public required string Resource { get; init; }

    /// <summary>
    /// Resource instance id or key that the user is requesting operation approval for.
    /// </summary>
    public string? ResourceInstance { get; init; }

    /// <summary>Tenant id or key that the user is requesting operation approval for.</summary>
    public required string Tenant { get; init; }

    internal static void WriteJson(JsonOutput json, OperationApprovalCreateDetails value)
    {
        var fields = json.Object("OperationApprovalCreateDetails");
        fields.Required("resource", value.Resource, JsonOutput.Text);
        fields.Optional("resource_instance", value.ResourceInstance, JsonOutput.Text);
        fields.Required("tenant", value.Tenant, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("OperationApprovalCreateDetails")
            .Add("Resource", Resource)
            .Add("ResourceInstance", ResourceInstance)
            .Add("Tenant", Tenant)
            .ToString();
}
