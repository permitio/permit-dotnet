// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.Pdps.RefreshAllAsync</c> or <c>permit.Pdps.RefreshAsync</c>.
/// </summary>
public sealed record PdpDataRefreshRequest
{
    /// <summary>
    /// Optional human-readable reason for the refresh, propagated to the OPAL DataUpdate and
    /// visible in PDP/OPAL logs.
    /// </summary>
    public string? Reason { get; init; }

    /// <summary>
    /// For sharded PDPs, target only this shard. When omitted, the refresh targets the PDP's main
    /// topic (all shards).
    /// </summary>
    public long? ShardId { get; init; }

    internal static void WriteJson(JsonOutput json, PdpDataRefreshRequest value)
    {
        var fields = json.Object("PdpDataRefreshRequest");
        fields.Optional("reason", value.Reason, JsonOutput.Text);
        fields.Optional("shard_id", value.ShardId, JsonOutput.Integer);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PdpDataRefreshRequest")
            .Add("Reason", Reason)
            .Add("ShardId", ShardId)
            .ToString();
}
