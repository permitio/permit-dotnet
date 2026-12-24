using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>Which condition set rules to list, and which page of them.</summary>
public sealed record ConditionSetRuleListOptions : ListOptions
{
    /// <summary>
    /// Lists only the rules of the user set with this key or ID. The rules of a role are under the
    /// user set that the API made for it, which <see cref="ConditionSetRuleRead.UserSet"/> names.
    /// </summary>
    public string? UserSet { get; init; }

    /// <summary>
    /// Lists only the rules for the action with this key, such as <c>read</c>. For
    /// <c>document:read</c>, as a new rule takes it, the API finds no rules.
    /// </summary>
    public string? Permission { get; init; }

    /// <summary>
    /// Lists only the rules of the resource set with this key or ID. The rules of a whole resource
    /// are under the resource set that the API made for it, which
    /// <see cref="ConditionSetRuleRead.ResourceSet"/> names.
    /// </summary>
    public string? ResourceSet { get; init; }

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("user_set", UserSet)
            .AddFilter("permission", Permission)
            .AddFilter("resource_set", ResourceSet);
}
