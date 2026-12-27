// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.PolicyGuards.CreateRuleAsync</c>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record PolicyGuardRuleCreate
{
    /// <summary>The key of the action.</summary>
    public required string ActionKey { get; init; }

    /// <summary>
    /// Whether the rule allows or denies the permission. Before you deny a permission, delete the
    /// condition set rules that allow it. The guard then also protects the user set and the
    /// resource set.
    /// </summary>
    /// <remarks>
    /// If True, the permission will be allowed for the role in the policy guard across all projects
    /// within the policy scope, and the permission will be locked from further editing.
    /// </remarks>
    public required bool IsAllowed { get; init; }

    /// <summary>The key of the resource.</summary>
    public required string ResourceKey { get; init; }

    /// <summary>The resource set that the permission will be applied to.</summary>
    public PolicyGuardConditionSet? ResourceSet { get; init; }

    /// <summary>The key of a top-level role. A rule cannot be for the role of a resource.</summary>
    /// <remarks>The key of the role.</remarks>
    public string? RoleKey { get; init; }

    /// <summary>The user set that the permission will be applied to.</summary>
    public PolicyGuardConditionSet? UserSet { get; init; }

    internal static void WriteJson(JsonOutput json, PolicyGuardRuleCreate value)
    {
        var fields = json.Object("PolicyGuardRuleCreate");
        fields.Required("action_key", value.ActionKey, JsonOutput.Text);
        fields.Required("is_allowed", value.IsAllowed, JsonOutput.Boolean);
        fields.Required("resource_key", value.ResourceKey, JsonOutput.Text);
        fields.Optional("resource_set", value.ResourceSet, PolicyGuardConditionSet.WriteJson);
        fields.Optional("role_key", value.RoleKey, JsonOutput.Text);
        fields.Optional("user_set", value.UserSet, PolicyGuardConditionSet.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PolicyGuardRuleCreate")
            .Add("ActionKey", ActionKey)
            .Add("IsAllowed", IsAllowed)
            .Add("ResourceKey", ResourceKey)
            .Add("ResourceSet", ResourceSet)
            .Add("RoleKey", RoleKey)
            .Add("UserSet", UserSet)
            .ToString();
}
