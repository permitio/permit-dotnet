// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.PolicyGuards.CreateScopeAsync</c>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record PolicyGuardScopeCreate
{
    /// <summary>The unique key of the policy guard scope.</summary>
    public required string Key { get; init; }

    /// <summary>List of projects that this policy guard is assigned to.</summary>
    public IReadOnlyList<PolicyGuardScopeDetailCreate>? PolicyGuardScopeDetails { get; init; }

    internal static void WriteJson(JsonOutput json, PolicyGuardScopeCreate value)
    {
        var fields = json.Object("PolicyGuardScopeCreate");
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Optional(
            "policy_guard_scope_details",
            value.PolicyGuardScopeDetails,
            JsonOutput.List<PolicyGuardScopeDetailCreate>(PolicyGuardScopeDetailCreate.WriteJson)
        );
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PolicyGuardScopeCreate")
            .Add("Key", Key)
            .Add("PolicyGuardScopeDetails", PolicyGuardScopeDetails)
            .ToString();
}
