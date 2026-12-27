// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.Groups.GetAsync</c>, <c>permit.Groups.ListAsync</c>,
/// <c>permit.Groups.ListChildrenAsync</c> and 1 more.
/// </summary>
public sealed record GroupRead
{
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

    /// <summary>
    /// In the results of <c>ListChildrenAsync</c> and <c>ListParentsAsync</c>, this is the ID of
    /// the relationship between the two groups, not of the group. Use the key of the group there.
    /// </summary>
    public string Id { get; init; } = "";

    internal static GroupRead ReadJson(JsonInput json)
    {
        var fields = json.Object("GroupRead");
        return new()
        {
            GroupInstanceKey = fields.Required("group_instance_key", JsonInput.Text),
            GroupResourceTypeKey = fields.Optional("group_resource_type_key", JsonInput.Text),
            GroupTenant = fields.Required("group_tenant", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("GroupRead")
            .Add("GroupInstanceKey", GroupInstanceKey)
            .Add("GroupResourceTypeKey", GroupResourceTypeKey)
            .Add("GroupTenant", GroupTenant)
            .Add("Id", Id)
            .ToString();
}
