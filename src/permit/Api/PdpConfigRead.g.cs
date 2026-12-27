// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Returned by <c>permit.Pdps.ListAsync</c>.</summary>
/// <remarks>
/// It does not have the API key of the PDP. <c>permit.ApiKeys.GetEnvironmentKeyAsync</c> returns
/// the key of the environment.
/// </remarks>
public sealed record PdpConfigRead
{
    /// <summary>Whether debug audit logs are enabled or not.</summary>
    public bool DebugAuditLogs { get; init; } = true;

    /// <summary>Unique id of the environment that the pdp_config belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>The ID.</summary>
    public string Id { get; init; } = "";

    /// <summary>The minimum image version of PDP that can connect to this config.</summary>
    public string? MinPdpVersion { get; init; }

    /// <summary>The name.</summary>
    public string? Name { get; init; }

    /// <summary>The number of shards of the PDP, or null for a PDP without shards.</summary>
    public long? NumShards { get; init; }

    /// <summary>Unique id of the organization that the pdp_config belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the pdp_config belongs to.</summary>
    public string ProjectId { get; init; } = "";

    internal static PdpConfigRead ReadJson(JsonInput json)
    {
        var fields = json.Object("PdpConfigRead");
        return new()
        {
            DebugAuditLogs = fields.OptionalValue("debug_audit_logs", JsonInput.Boolean) ?? true,
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            MinPdpVersion = fields.Optional("min_pdp_version", JsonInput.Text),
            Name = fields.Optional("name", JsonInput.Text),
            NumShards = fields.OptionalValue("num_shards", JsonInput.Integer),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PdpConfigRead")
            .Add("DebugAuditLogs", DebugAuditLogs)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("MinPdpVersion", MinPdpVersion)
            .Add("Name", Name)
            .Add("NumShards", NumShards)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .ToString();
}
