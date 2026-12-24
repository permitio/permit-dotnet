// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.Elements.ApproveOperationApprovalAsync</c>,
/// <c>permit.Elements.DenyOperationApprovalAsync</c> or
/// <c>permit.Elements.UpdateOperationApprovalReviewerAsync</c>.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record OperationApprovalReview
{
    /// <summary>If you leave it out, the API removes the comment of an earlier review.</summary>
    /// <remarks>Comment provided by the reviewer_user_id.</remarks>
    public string? ReviewerComment { get; init; }

    internal static void WriteJson(JsonOutput json, OperationApprovalReview value)
    {
        var fields = json.Object("OperationApprovalReview");
        fields.Optional("reviewer_comment", value.ReviewerComment, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("OperationApprovalReview")
            .Add("ReviewerComment", ReviewerComment)
            .ToString();
}
