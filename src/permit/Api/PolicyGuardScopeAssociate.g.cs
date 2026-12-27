// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.PolicyGuards.AssociateProjectAsync</c> or
/// <c>permit.PolicyGuards.DisassociateProjectAsync</c>.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record PolicyGuardScopeAssociate
{
    /// <summary>The key or ID of the project.</summary>
    public required string ProjectId { get; init; }

    internal static void WriteJson(JsonOutput json, PolicyGuardScopeAssociate value)
    {
        var fields = json.Object("PolicyGuardScopeAssociate");
        fields.Required("project_id", value.ProjectId, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PolicyGuardScopeAssociate")
            .Add("ProjectId", ProjectId)
            .ToString();
}
