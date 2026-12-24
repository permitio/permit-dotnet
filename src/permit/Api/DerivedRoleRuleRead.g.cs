// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Returned by <c>permit.ResourceRoles.CreateRoleDerivationAsync</c>.</summary>
public sealed record DerivedRoleRuleRead
{
    /// <summary>
    /// The relation key that needs to exist between the resource and the related resource.
    /// </summary>
    public string LinkedByRelation { get; init; } = "";

    /// <summary>
    /// The resource key that needs to exist on the related role (from the relation).
    /// </summary>
    public string OnResource { get; init; } = "";

    /// <summary>
    /// The relation id that needs to exist between the resource and the related resource.
    /// </summary>
    public string RelationId { get; init; } = "";

    /// <summary>
    /// The resource id that needs to exist on the related role (from the relation).
    /// </summary>
    public string ResourceId { get; init; } = "";

    /// <summary>
    /// The role key that needs to exist on the related resource (from the relation).
    /// </summary>
    public string Role { get; init; } = "";

    /// <summary>
    /// The role id that needs to exist on the related resource (from the relation).
    /// </summary>
    public string RoleId { get; init; } = "";

    /// <summary>The settings of the derived role rule.</summary>
    public RoleDerivationSettings? Settings { get; init; }

    internal static DerivedRoleRuleRead ReadJson(JsonInput json)
    {
        var fields = json.Object("DerivedRoleRuleRead");
        return new()
        {
            LinkedByRelation = fields.Required("linked_by_relation", JsonInput.Text),
            OnResource = fields.Required("on_resource", JsonInput.Text),
            RelationId = fields.Required("relation_id", JsonInput.Text),
            ResourceId = fields.Required("resource_id", JsonInput.Text),
            Role = fields.Required("role", JsonInput.Text),
            RoleId = fields.Required("role_id", JsonInput.Text),
            Settings = fields.Optional("when", RoleDerivationSettings.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("DerivedRoleRuleRead")
            .Add("LinkedByRelation", LinkedByRelation)
            .Add("OnResource", OnResource)
            .Add("RelationId", RelationId)
            .Add("ResourceId", ResourceId)
            .Add("Role", Role)
            .Add("RoleId", RoleId)
            .Add("Settings", Settings)
            .ToString();
}
