// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.Groups.AssignRoleToGroupAsync</c>,
/// <c>permit.Groups.AssignUserToGroupAsync</c>, <c>permit.Groups.CreateAsync</c> and 1 more.
/// </summary>
/// <remarks>
/// It holds no ID. Name the group in a call by its type and its key, such as <c>team:support</c>,
/// see <c>GroupInstanceKey</c>.
/// </remarks>
public sealed record GroupWithMembers
{
    /// <summary>
    /// The roles of the group, each with its object, such as <c>document:report-7#reviewer</c>. The
    /// list also has the group itself, such as <c>group:support#member</c>, and each group that it
    /// has joined, such as <c>group:engineering#group</c>. For a new group it has only
    /// <c>member</c>.
    /// </summary>
    public IReadOnlyList<string>? AssignedRoles { get; init; }

    /// <summary>
    /// The key of the group without its resource type, such as <c>support</c>. A call takes the key
    /// alone only for a group of the type <c>group</c>. For another type, put the type in front,
    /// such as <c>team:support</c>.
    /// </summary>
    public string GroupInstanceKey { get; init; } = "";

    /// <summary>The key of the resource type that the group belongs to.</summary>
    public string? GroupResourceTypeKey { get; init; }

    /// <summary>The tenant key or id that the group belongs to.</summary>
    public string GroupTenant { get; init; } = "";

    /// <summary>List of user ids that are assigned to this group.</summary>
    public IReadOnlyList<string>? Users { get; init; }

    internal static GroupWithMembers ReadJson(JsonInput json)
    {
        var fields = json.Object("GroupWithMembers");
        return new()
        {
            AssignedRoles = fields.Optional("assigned_roles", JsonInput.List(JsonInput.Text)),
            GroupInstanceKey = fields.Required("group_instance_key", JsonInput.Text),
            GroupResourceTypeKey = fields.Optional("group_resource_type_key", JsonInput.Text),
            GroupTenant = fields.Required("group_tenant", JsonInput.Text),
            Users = fields.Optional("users", JsonInput.List(JsonInput.Text)),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("GroupWithMembers")
            .Add("AssignedRoles", AssignedRoles)
            .Add("GroupInstanceKey", GroupInstanceKey)
            .Add("GroupResourceTypeKey", GroupResourceTypeKey)
            .Add("GroupTenant", GroupTenant)
            .Add("Users", Users)
            .ToString();
}
