// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="EnvironmentCopy"/>.</summary>
public sealed record EnvironmentCopyScope
{
    /// <summary>
    /// Custom policies to copy. These patterns match the policy files' paths with Unix shell-style
    /// wildcards (<c>*</c>, <c>?</c>, <c>[...]</c>).
    /// </summary>
    public EnvironmentCopyScopeFilters? CustomPolicies { get; init; }

    /// <summary>Resource sets to copy.</summary>
    public EnvironmentCopyScopeFilters? ResourceSets { get; init; }

    /// <summary>Resources to copy.</summary>
    public EnvironmentCopyScopeFilters? Resources { get; init; }

    /// <summary>Roles to copy.</summary>
    public EnvironmentCopyScopeFilters? Roles { get; init; }

    /// <summary>User sets to copy.</summary>
    public EnvironmentCopyScopeFilters? UserSets { get; init; }

    internal static void WriteJson(JsonOutput json, EnvironmentCopyScope value)
    {
        var fields = json.Object("EnvironmentCopyScope");
        fields.Optional(
            "custom_policies",
            value.CustomPolicies,
            EnvironmentCopyScopeFilters.WriteJson
        );
        fields.Optional("resource_sets", value.ResourceSets, EnvironmentCopyScopeFilters.WriteJson);
        fields.Optional("resources", value.Resources, EnvironmentCopyScopeFilters.WriteJson);
        fields.Optional("roles", value.Roles, EnvironmentCopyScopeFilters.WriteJson);
        fields.Optional("user_sets", value.UserSets, EnvironmentCopyScopeFilters.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("EnvironmentCopyScope")
            .Add("CustomPolicies", CustomPolicies)
            .Add("ResourceSets", ResourceSets)
            .Add("Resources", Resources)
            .Add("Roles", Roles)
            .Add("UserSets", UserSets)
            .ToString();
}
