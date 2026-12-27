// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ElementsConfigRead"/>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record PermissionLevelRoleRead
{
    /// <summary>Unique id of the role.</summary>
    public string Id { get; init; } = "";

    /// <summary>The key of the role.</summary>
    public string Key { get; init; } = "";

    /// <summary>The name.</summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the resource.</summary>
    public string ResourceId { get; init; } = "";

    internal static PermissionLevelRoleRead ReadJson(JsonInput json)
    {
        var fields = json.Object("PermissionLevelRoleRead");
        return new()
        {
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            ResourceId = fields.Required("resource_id", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PermissionLevelRoleRead")
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("ResourceId", ResourceId)
            .ToString();
}
