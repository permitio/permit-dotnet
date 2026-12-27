// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.Groups.AssignUserToGroupAsync</c> or
/// <c>permit.Groups.RemoveUserFromGroupAsync</c>.
/// </summary>
public sealed record GroupAssignUser
{
    /// <summary>
    /// The group's tenant, by key or id. Not used: assigning or removing the user always acts in
    /// the group's own tenant, whatever this field says. The user need not already belong to that
    /// tenant: assigning grants the same membership as assigning the group's <c>member</c> role
    /// through role assignments.
    /// </summary>
    public required string Tenant { get; init; }

    internal static void WriteJson(JsonOutput json, GroupAssignUser value)
    {
        var fields = json.Object("GroupAssignUser");
        fields.Required("tenant", value.Tenant, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("GroupAssignUser")
            .Add("Tenant", Tenant)
            .ToString();
}
