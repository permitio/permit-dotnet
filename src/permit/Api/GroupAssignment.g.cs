// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.Groups.JoinGroupAsync</c> or <c>permit.Groups.LeaveGroupAsync</c>.
/// </summary>
public sealed record GroupAssignment
{
    /// <summary>
    /// Either the unique id of the group, or its resource instance key alone, such as
    /// <c>support</c>, not <c>team:support</c>.
    /// </summary>
    public required string GroupInstanceKey { get; init; }

    internal static void WriteJson(JsonOutput json, GroupAssignment value)
    {
        var fields = json.Object("GroupAssignment");
        fields.Required("group_instance_key", value.GroupInstanceKey, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("GroupAssignment")
            .Add("GroupInstanceKey", GroupInstanceKey)
            .ToString();
}
