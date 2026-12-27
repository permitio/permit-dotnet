// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ElementsConfigUpdate"/>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record WebhookUpdate
{
    /// <summary>If you leave it out, the webhook loses the token that it has.</summary>
    /// <remarks>An optional bearer token to use to authenticate the request.</remarks>
    public Secret? BearerToken { get; init; }

    /// <summary>The url to POST the webhook to.</summary>
    public required string Url { get; init; }

    internal static void WriteJson(JsonOutput json, WebhookUpdate value)
    {
        var fields = json.Object("WebhookUpdate");
        fields.Optional("bearer_token", value.BearerToken, Secret.WriteJson);
        fields.Required("url", value.Url, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("WebhookUpdate")
            .Add("BearerToken", BearerToken)
            .Redact("Url", Url)
            .ToString();
}
