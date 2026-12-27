// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Groups.CreateAsync</c>.</summary>
public sealed record GroupCreate
{
    /// <summary>
    /// The key of the new group without its resource type, such as <c>support</c>, not
    /// <c>team:support</c>.
    /// </summary>
    public required string GroupInstanceKey { get; init; }

    /// <summary>The key of the resource type that the group belongs to.</summary>
    public string? GroupResourceTypeKey { get; init; }

    /// <summary>The tenant key or id that the group belongs to.</summary>
    public required string GroupTenant { get; init; }

    internal static void WriteJson(JsonOutput json, GroupCreate value)
    {
        var fields = json.Object("GroupCreate");
        fields.Required("group_instance_key", value.GroupInstanceKey, JsonOutput.Text);
        fields.Optional("group_resource_type_key", value.GroupResourceTypeKey, JsonOutput.Text);
        fields.Required("group_tenant", value.GroupTenant, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("GroupCreate")
            .Add("GroupInstanceKey", GroupInstanceKey)
            .Add("GroupResourceTypeKey", GroupResourceTypeKey)
            .Add("GroupTenant", GroupTenant)
            .ToString();
}
