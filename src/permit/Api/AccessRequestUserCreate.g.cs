// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.AccessRequests.CreateAsync</c> or
/// <c>permit.Elements.CreateAccessRequestAsync</c>.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record AccessRequestUserCreate
{
    /// <summary>Details of the access request, including the resource and tenant.</summary>
    public required AccessRequestCreateDetails Details { get; init; }

    /// <summary>Optional business justification provided by the user requesting access.</summary>
    public string? Reason { get; init; }

    internal static void WriteJson(JsonOutput json, AccessRequestUserCreate value)
    {
        var fields = json.Object("AccessRequestUserCreate");
        fields.Required(
            "access_request_details",
            value.Details,
            AccessRequestCreateDetails.WriteJson
        );
        fields.Optional("reason", value.Reason, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AccessRequestUserCreate")
            .Add("Details", Details)
            .Add("Reason", Reason)
            .ToString();
}
