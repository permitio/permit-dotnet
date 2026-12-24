// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="GroupRoleRead"/>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record GroupRoleResource
{
    /// <summary>The ID.</summary>
    public string Id { get; init; } = "";

    /// <summary>The key.</summary>
    public string Key { get; init; } = "";

    internal static GroupRoleResource ReadJson(JsonInput json)
    {
        var fields = json.Object("GroupRoleResource");
        return new()
        {
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("GroupRoleResource")
            .Add("Id", Id)
            .Add("Key", Key)
            .ToString();
}
