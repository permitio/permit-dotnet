// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ResourceRoles.DeleteRoleDerivationAsync</c>.</summary>
public sealed record DerivedRoleRuleDelete
{
    /// <summary>
    /// The relation key that needs to exist between the resource and the related resource.
    /// </summary>
    public required string LinkedByRelation { get; init; }

    /// <summary>
    /// The resource key that needs to exist on the related role (from the relation).
    /// </summary>
    public required string OnResource { get; init; }

    /// <summary>
    /// The role key that needs to exist on the related resource (from the relation).
    /// </summary>
    public required string Role { get; init; }

    /// <summary>The settings of the derived role rule.</summary>
    public RoleDerivationSettings? Settings { get; init; }

    internal static void WriteJson(JsonOutput json, DerivedRoleRuleDelete value)
    {
        var fields = json.Object("DerivedRoleRuleDelete");
        fields.Required("linked_by_relation", value.LinkedByRelation, JsonOutput.Text);
        fields.Required("on_resource", value.OnResource, JsonOutput.Text);
        fields.Required("role", value.Role, JsonOutput.Text);
        fields.Optional("when", value.Settings, RoleDerivationSettings.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("DerivedRoleRuleDelete")
            .Add("LinkedByRelation", LinkedByRelation)
            .Add("OnResource", OnResource)
            .Add("Role", Role)
            .Add("Settings", Settings)
            .ToString();
}
