// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Elements.CreateOperationApprovalAsync</c>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record OperationApprovalUserCreate
{
    /// <summary>Details of the operation approval, including the resource and tenant.</summary>
    public required OperationApprovalCreateDetails Details { get; init; }

    /// <summary>
    /// Optional business justification provided by the user requesting operation approval.
    /// </summary>
    public string? Reason { get; init; }

    internal static void WriteJson(JsonOutput json, OperationApprovalUserCreate value)
    {
        var fields = json.Object("OperationApprovalUserCreate");
        fields.Required(
            "access_request_details",
            value.Details,
            OperationApprovalCreateDetails.WriteJson
        );
        fields.Optional("reason", value.Reason, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("OperationApprovalUserCreate")
            .Add("Details", Details)
            .Add("Reason", Reason)
            .ToString();
}
