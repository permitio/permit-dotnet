// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ResourceRoleRead"/> or <see cref="RoleRead"/>.</summary>
public sealed record DerivedRoleBlockRead
{
    /// <summary>The unique id of the derived_role.</summary>
    public string Id { get; init; } = "";

    /// <summary>The rules of the derived role.</summary>
    public IReadOnlyList<DerivedRoleRuleRead> UsersWithRole { get; init; } = [];

    /// <summary>The settings of the derived role.</summary>
    public RoleDerivationSettings? Settings { get; init; }

    internal static DerivedRoleBlockRead ReadJson(JsonInput json)
    {
        var fields = json.Object("DerivedRoleBlockRead");
        return new()
        {
            Id = fields.Required("id", JsonInput.Text),
            UsersWithRole = fields.Optional(
                "users_with_role",
                JsonInput.List(DerivedRoleRuleRead.ReadJson)
            ) ?? [],
            Settings = fields.Optional("when", RoleDerivationSettings.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("DerivedRoleBlockRead")
            .Add("Id", Id)
            .Add("UsersWithRole", UsersWithRole)
            .Add("Settings", Settings)
            .ToString();
}
