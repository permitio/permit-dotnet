// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="OperationApprovalListItem"/> or <see cref="OperationApprovalRead"/>.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record OperationApprovalDetails
{
    /// <summary>
    /// Element config id or key that the user is requesting operation approval from.
    /// </summary>
    public string? ElementsConfigId { get; init; }

    /// <summary>Resource id or key that the user is requesting operation approval for.</summary>
    public string Resource { get; init; } = "";

    /// <summary>
    /// Resource instance id or key that the user is requesting operation approval for.
    /// </summary>
    public string ResourceInstance { get; init; } = "";

    /// <summary>Tenant id or key that the user is requesting operation approval for.</summary>
    public string Tenant { get; init; } = "";

    internal static OperationApprovalDetails ReadJson(JsonInput json)
    {
        var fields = json.Object("OperationApprovalDetails");
        return new()
        {
            ElementsConfigId = fields.Optional("element_config_id", JsonInput.Text),
            Resource = fields.Required("resource", JsonInput.Text),
            ResourceInstance = fields.Required("resource_instance", JsonInput.Text),
            Tenant = fields.Required("tenant", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("OperationApprovalDetails")
            .Add("ElementsConfigId", ElementsConfigId)
            .Add("Resource", Resource)
            .Add("ResourceInstance", ResourceInstance)
            .Add("Tenant", Tenant)
            .ToString();
}
