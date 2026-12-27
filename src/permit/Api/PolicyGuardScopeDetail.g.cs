// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="PolicyGuardScopeRead"/>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record PolicyGuardScopeDetail
{
    /// <summary>Unique id of the project that the object belongs to.</summary>
    public string ProjectId { get; init; } = "";

    internal static PolicyGuardScopeDetail ReadJson(JsonInput json)
    {
        var fields = json.Object("PolicyGuardScopeDetail");
        return new()
        {
            ProjectId = fields.Required("project_id", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PolicyGuardScopeDetail")
            .Add("ProjectId", ProjectId)
            .ToString();
}
