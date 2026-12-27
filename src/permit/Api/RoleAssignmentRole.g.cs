// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="RoleAssignmentDetailedRead"/>.</summary>
public sealed record RoleAssignmentRole
{
    /// <summary>The ID.</summary>
    public string Id { get; init; } = "";

    /// <summary>The key.</summary>
    public string Key { get; init; } = "";

    /// <summary>The name.</summary>
    public string Name { get; init; } = "";

    /// <summary>The permissions.</summary>
    public IReadOnlyList<string>? Permissions { get; init; }

    internal static RoleAssignmentRole ReadJson(JsonInput json)
    {
        var fields = json.Object("RoleAssignmentRole");
        return new()
        {
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            Permissions = fields.Optional("permissions", JsonInput.List(JsonInput.Text)),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RoleAssignmentRole")
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("Permissions", Permissions)
            .ToString();
}
