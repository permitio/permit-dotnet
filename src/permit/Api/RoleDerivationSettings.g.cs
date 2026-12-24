// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.ResourceRoles.UpdateRoleDerivationConditionsAsync</c>. Returned by
/// <c>permit.ResourceRoles.UpdateRoleDerivationConditionsAsync</c>.
/// </summary>
public sealed record RoleDerivationSettings
{
    /// <summary>
    /// If true, the derived role or the specific rule will not apply if the resource has any direct
    /// role.
    /// </summary>
    public bool NoDirectRolesOnObject { get; init; }

    internal static RoleDerivationSettings ReadJson(JsonInput json)
    {
        var fields = json.Object("RoleDerivationSettings");
        return new()
        {
            NoDirectRolesOnObject = fields.OptionalValue(
                "no_direct_roles_on_object",
                JsonInput.Boolean
            ) ?? false,
        };
    }

    internal static void WriteJson(JsonOutput json, RoleDerivationSettings value)
    {
        var fields = json.Object("RoleDerivationSettings");
        fields.Required(
            "no_direct_roles_on_object",
            value.NoDirectRolesOnObject,
            JsonOutput.Boolean
        );
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RoleDerivationSettings")
            .Add("NoDirectRolesOnObject", NoDirectRolesOnObject)
            .ToString();
}
