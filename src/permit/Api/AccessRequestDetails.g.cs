// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="AccessRequestListItem"/> or <see cref="AccessRequestRead"/>.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record AccessRequestDetails
{
    /// <summary>Element config id or key that the user is requesting access request from.</summary>
    public string? ElementsConfigId { get; init; }

    /// <summary>Resource id or key that the user is requesting access to.</summary>
    public string Resource { get; init; } = "";

    /// <summary>
    /// Either the unique id of the resource instance that the user is requesting access to, or the
    /// URL-friendly key of the &lt;resource_key:resource_instance_key&gt; (i.e: file:my_file).
    /// </summary>
    public string? ResourceInstance { get; init; }

    /// <summary>Role id or key that the user is requesting access to.</summary>
    public string Role { get; init; } = "";

    /// <summary>Tenant id or key that the user is requesting access to.</summary>
    public string Tenant { get; init; } = "";

    internal static AccessRequestDetails ReadJson(JsonInput json)
    {
        var fields = json.Object("AccessRequestDetails");
        return new()
        {
            ElementsConfigId = fields.Optional("element_config_id", JsonInput.Text),
            Resource = fields.Required("resource", JsonInput.Text),
            ResourceInstance = fields.Optional("resource_instance", JsonInput.Text),
            Role = fields.Required("role", JsonInput.Text),
            Tenant = fields.Required("tenant", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AccessRequestDetails")
            .Add("ElementsConfigId", ElementsConfigId)
            .Add("Resource", Resource)
            .Add("ResourceInstance", ResourceInstance)
            .Add("Role", Role)
            .Add("Tenant", Tenant)
            .ToString();
}
