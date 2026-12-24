// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.Pdps.RefreshAllAsync</c> or <c>permit.Pdps.RefreshAsync</c>.
/// </summary>
public sealed record PdpDataRefreshResponse
{
    /// <summary>The ids of the PDP configurations that were targeted by this refresh.</summary>
    public IReadOnlyList<string> PdpIds { get; init; } = [];

    /// <summary>
    /// The ID of this refresh. If it is for several PDPs, each of them gets an update with an ID of
    /// its own.
    /// </summary>
    public string UpdateId { get; init; } = "";

    internal static PdpDataRefreshResponse ReadJson(JsonInput json)
    {
        var fields = json.Object("PdpDataRefreshResponse");
        return new()
        {
            PdpIds = fields.Required("pdp_ids", JsonInput.List(JsonInput.Text)),
            UpdateId = fields.Required("update_id", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PdpDataRefreshResponse")
            .Add("PdpIds", PdpIds)
            .Add("UpdateId", UpdateId)
            .ToString();
}
