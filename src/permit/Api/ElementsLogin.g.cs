// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Returned by <c>permit.Elements.LoginAsUserAsync</c>.</summary>
public sealed record ElementsLogin
{
    /// <summary>
    /// Pass it as <c>elementsToken</c> to the other methods of <c>permit.Elements</c>, which then
    /// act as this user.
    /// </summary>
    public Secret? ElementsToken { get; init; }

    /// <summary>Why the API refused the login, or null after a successful login.</summary>
    public string? Error { get; init; }

    /// <summary>
    /// The HTTP status that belongs to <c>Error</c>, such as 404. Null after a successful login.
    /// The status of the reply itself is 200 in both cases.
    /// </summary>
    public long? ErrorCode { get; init; }

    /// <summary>
    /// What the error is about, such as the user that the API did not find. Null after a successful
    /// login.
    /// </summary>
    public string? Extra { get; init; }

    /// <summary>
    /// Where the browser finishes the login. The URL holds the token, so do not log it. If the API
    /// refused the login, the URL leads to a page with the error.
    /// </summary>
    public Secret RedirectUrl { get; init; } = new("");

    /// <summary>
    /// The token in <c>RedirectUrl</c>. It works once and for a short time: the browser that opens
    /// the URL gets a session cookie for it. The methods of <c>permit.Elements</c> do not take it,
    /// see <c>ElementsToken</c>.
    /// </summary>
    public Secret? Token { get; init; }

    internal static ElementsLogin ReadJson(JsonInput json)
    {
        var fields = json.Object("ElementsLogin");
        return new()
        {
            ElementsToken = fields.Optional("element_bearer_token", Secret.ReadJson),
            Error = fields.Optional("error", JsonInput.Text),
            ErrorCode = fields.OptionalValue("error_code", JsonInput.Integer),
            Extra = fields.Optional("extra", JsonInput.Text),
            RedirectUrl = fields.Required("redirect_url", Secret.ReadJson),
            Token = fields.Optional("token", Secret.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ElementsLogin")
            .Add("ElementsToken", ElementsToken)
            .Add("Error", Error)
            .Add("ErrorCode", ErrorCode)
            .Add("Extra", Extra)
            .Add("RedirectUrl", RedirectUrl)
            .Add("Token", Token)
            .ToString();
}
