// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.AccessRequests.ApproveAsync</c>,
/// <c>permit.AccessRequests.UpdateReviewerAsync</c>,
/// <c>permit.Elements.ApproveAccessRequestAsync</c> and 1 more.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record AccessRequestReview
{
    /// <summary>If you leave it out, the API removes the comment of an earlier review.</summary>
    /// <remarks>Comment provided by the reviewer_user_id.</remarks>
    public string? ReviewerComment { get; init; }

    /// <summary>
    /// Set it only for <c>permit.Elements.UpdateAccessRequestReviewerAsync</c>, which changes the
    /// role that the request asks for. The methods that approve a request refuse it.
    /// </summary>
    /// <remarks>Role id or key that the user is requesting access to.</remarks>
    public string? Role { get; init; }

    internal static void WriteJson(JsonOutput json, AccessRequestReview value)
    {
        var fields = json.Object("AccessRequestReview");
        fields.Optional("reviewer_comment", value.ReviewerComment, JsonOutput.Text);
        fields.Optional("role", value.Role, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AccessRequestReview")
            .Add("ReviewerComment", ReviewerComment)
            .Add("Role", Role)
            .ToString();
}
