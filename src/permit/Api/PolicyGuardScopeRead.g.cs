// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.PolicyGuards.CreateScopeAsync</c>,
/// <c>permit.PolicyGuards.GetScopeAsync</c> or <c>permit.PolicyGuards.ListScopesAsync</c>.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record PolicyGuardScopeRead
{
    /// <summary>Unique id of the object.</summary>
    public string Id { get; init; } = "";

    /// <summary>The unique key of the policy guard scope.</summary>
    public string Key { get; init; } = "";

    /// <summary>Unique id of the organization that the object belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>List of projects that this policy guard is assigned to.</summary>
    public IReadOnlyList<PolicyGuardScopeDetail>? PolicyGuardScopeDetails { get; init; }

    internal static PolicyGuardScopeRead ReadJson(JsonInput json)
    {
        var fields = json.Object("PolicyGuardScopeRead");
        return new()
        {
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            PolicyGuardScopeDetails = fields.Optional(
                "policy_guard_scope_details",
                JsonInput.List(PolicyGuardScopeDetail.ReadJson)
            ),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PolicyGuardScopeRead")
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("OrganizationId", OrganizationId)
            .Add("PolicyGuardScopeDetails", PolicyGuardScopeDetails)
            .ToString();
}
