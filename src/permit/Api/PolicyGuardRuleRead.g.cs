// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Returned by <c>permit.PolicyGuards.ListRulesAsync</c>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record PolicyGuardRuleRead
{
    /// <summary>The key of the action.</summary>
    public string ActionKey { get; init; } = "";

    /// <summary>Unique id of the object.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// If True, the permission will be allowed for the role in the policy guard across all projects
    /// within the policy scope, and the permission will be locked from further editing.
    /// </summary>
    public bool IsAllowed { get; init; }

    /// <summary>Unique id of the organization that the object belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>The key of the resource.</summary>
    public string ResourceKey { get; init; } = "";

    /// <summary>The resource set that the permission will be applied to.</summary>
    public PolicyGuardConditionSet? ResourceSet { get; init; }

    /// <summary>The key of the role.</summary>
    public string? RoleKey { get; init; }

    /// <summary>The unique identifier of the policy guard.</summary>
    public string ScopeId { get; init; } = "";

    /// <summary>The user set that the permission will be applied to.</summary>
    public PolicyGuardConditionSet? UserSet { get; init; }

    internal static PolicyGuardRuleRead ReadJson(JsonInput json)
    {
        var fields = json.Object("PolicyGuardRuleRead");
        return new()
        {
            ActionKey = fields.Required("action_key", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            IsAllowed = fields.Required("is_allowed", JsonInput.Boolean),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ResourceKey = fields.Required("resource_key", JsonInput.Text),
            ResourceSet = fields.Optional("resource_set", PolicyGuardConditionSet.ReadJson),
            RoleKey = fields.Optional("role_key", JsonInput.Text),
            ScopeId = fields.Required("scope_id", JsonInput.Text),
            UserSet = fields.Optional("user_set", PolicyGuardConditionSet.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PolicyGuardRuleRead")
            .Add("ActionKey", ActionKey)
            .Add("Id", Id)
            .Add("IsAllowed", IsAllowed)
            .Add("OrganizationId", OrganizationId)
            .Add("ResourceKey", ResourceKey)
            .Add("ResourceSet", ResourceSet)
            .Add("RoleKey", RoleKey)
            .Add("ScopeId", ScopeId)
            .Add("UserSet", UserSet)
            .ToString();
}
