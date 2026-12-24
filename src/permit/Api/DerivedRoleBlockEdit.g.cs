// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="ResourceRoleCreate"/>, <see cref="ResourceRoleUpdate"/>,
/// <see cref="RoleBlockEditable"/> and 3 more.
/// </summary>
/// <remarks>
/// For a role that exists, the API keeps the part that this leaves out. <c>UsersWithRole</c>
/// replaces the list of rules, but a rule that the role already has keeps its old settings. To
/// change those, remove the rule with one call and add it with the next. The <c>Settings</c> of
/// this block count for all rules of the role. To change them for a role that exists, use an update
/// of the role and not <c>permit.Roles.BulkReplaceAsync</c>.
/// </remarks>
public sealed record DerivedRoleBlockEdit
{
    /// <summary>The rules of the derived role.</summary>
    public IReadOnlyList<DerivedRoleRuleCreate>? UsersWithRole { get; init; }

    /// <summary>The settings of the derived role.</summary>
    public RoleDerivationSettings? Settings { get; init; }

    internal static void WriteJson(JsonOutput json, DerivedRoleBlockEdit value)
    {
        var fields = json.Object("DerivedRoleBlockEdit");
        fields.Optional(
            "users_with_role",
            value.UsersWithRole,
            JsonOutput.List<DerivedRoleRuleCreate>(DerivedRoleRuleCreate.WriteJson)
        );
        fields.Optional("when", value.Settings, RoleDerivationSettings.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("DerivedRoleBlockEdit")
            .Add("UsersWithRole", UsersWithRole)
            .Add("Settings", Settings)
            .ToString();
}
