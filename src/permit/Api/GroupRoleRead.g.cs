// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Returned by <c>permit.Groups.ListRolesAsync</c>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record GroupRoleRead
{
    /// <summary>The key.</summary>
    public string Key { get; init; } = "";

    /// <summary>The resource.</summary>
    public GroupRoleResource Resource { get; init; } = new();

    /// <summary>The resource instance.</summary>
    public GroupRoleResource ResourceInstance { get; init; } = new();

    internal static GroupRoleRead ReadJson(JsonInput json)
    {
        var fields = json.Object("GroupRoleRead");
        return new()
        {
            Key = fields.Required("key", JsonInput.Text),
            Resource = fields.Required("resource", GroupRoleResource.ReadJson),
            ResourceInstance = fields.Required("resource_instance", GroupRoleResource.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("GroupRoleRead")
            .Add("Key", Key)
            .Add("Resource", Resource)
            .Add("ResourceInstance", ResourceInstance)
            .ToString();
}
