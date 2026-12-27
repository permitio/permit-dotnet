// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="EnvironmentCreate"/>, <see cref="EnvironmentRead"/>,
/// <see cref="EnvironmentUpdate"/> and 1 more.
/// </summary>
/// <remarks>
/// A config that the API returned does not send its null properties back. To copy it to another
/// environment, set <c>ClearAudience</c>, <c>ClearIssuer</c> or <c>ClearUserKeyClaim</c> for each
/// of these that is null, such as <c>config with { ClearIssuer = true }</c>. Otherwise the other
/// environment can keep its own value.
/// </remarks>
public sealed record JwksConfig
{
    /// <summary>
    /// The audience an Elements user JWT's 'aud' claim must contain; with a list, a token naming at
    /// least one of them is accepted. When set, a token minted for any other audience is rejected.
    /// Setting it alone does not check the issuer: on Entra ID set <c>issuer</c> too, or a token
    /// another tenant issued for this audience is accepted. Cognito access tokens carry no 'aud'
    /// (they carry <c>client_id</c>), so only Cognito ID tokens pass when it is set. Required on
    /// the same shared-host and Firebase Auth configs as <c>issuer</c> (see its description). An
    /// update that leaves it null keeps the stored value, unless its <c>Clear</c> property is set.
    /// </summary>
    public IReadOnlyList<string>? Audience { get; init; }

    /// <summary>Removes the audience.</summary>
    public bool ClearAudience { get; init; }

    /// <summary>
    /// The 'iss' claim an Elements user JWT must carry, compared exactly (an Auth0 issuer ends in
    /// '/'); with a list, a token from any one of them is accepted. When set, a token from any
    /// other issuer is rejected. Set it, together with <c>audience</c>, whenever the JWKS's keys
    /// also sign tokens for other applications: Entra ID (any <c>login.microsoftonline.com</c> JWKS
    /// URL, tenant-specific ones included, because Entra's signing keys are shared by every
    /// tenant), Google, Apple, or an Auth0 or Cognito tenant other applications use. For a
    /// <c>url</c> on one of those shared hosts (Entra, Google, Apple, Salesforce, LinkedIn,
    /// Facebook) both are required when the config is created or its <c>url</c> is set or changed,
    /// and by an update that leaves <c>user_key_claim</c> set and changes it, this or
    /// <c>audience</c>. On Firebase Auth's JWKS (any URL whose last path segment is
    /// <c>securetoken@system.gserviceaccount.com</c> or <c>sessionCookiePublicKeys</c>, in any
    /// case) both are required on those writes, and Elements login and invite approval are refused
    /// until both are set: <c>issuer</c> 'https://securetoken.google.com/&lt;project-id&gt;'
    /// (session cookies: 'https://session.firebase.google.com/&lt;project-id&gt;') and
    /// <c>audience</c> '&lt;project-id&gt;'. A value left unset is taken from the token itself, so
    /// it checks nothing. An update that leaves it null keeps the stored value, unless its
    /// <c>Clear</c> property is set.
    /// </summary>
    public IReadOnlyList<string>? Issuer { get; init; }

    /// <summary>Removes the issuer.</summary>
    public bool ClearIssuer { get; init; }

    /// <summary>
    /// The public keys. A config needs them or a <c>Url</c>, and with a <c>Url</c> the API uses the
    /// keys from there.
    /// </summary>
    public Jwks? Jwks { get; init; }

    /// <summary>
    /// How many seconds the API keeps the keys that it loaded from <c>Url</c>. Null in a request
    /// sets 600.
    /// </summary>
    /// <remarks>JWKS cache TTL (in seconds).</remarks>
    public long? Ttl { get; init; }

    /// <summary>
    /// Where the API loads the public keys from. A config needs it or <c>Jwks</c>.
    /// </summary>
    public string? Url { get; init; }

    /// <summary>
    /// The claim of an Elements user JWT whose value is the Permit user key; unset means 'sub'.
    /// Elements login and invite approval read the user key from this claim only: a request's own
    /// <c>user_key_claim</c> is accepted only when omitted, 'sub', or equal to this one, and is
    /// otherwise rejected. The claim's value must be a non-empty string or an integer (read as its
    /// decimal string; a boolean, or a number with a fraction or exponent, is rejected); 'email' is
    /// accepted only from a token whose 'email_verified' is the JSON boolean true (that check
    /// applies only to a claim named exactly 'email'; tokens without 'email_verified', such as
    /// Entra ID's, or with the string 'true', as Sign in with Apple has sent, cannot use it, and an
    /// email-keyed user changes key when the IdP email changes). Name only a claim your IdP sets:
    /// claims the end user or the client can set (an OIDC 'nonce', 'name', 'aud', ...) are refused,
    /// and a custom claim filled from metadata the user can edit is just as unsafe. An update that
    /// leaves it null keeps the stored value, unless its <c>Clear</c> property is set. On a shared
    /// IdP host (Entra ID, Google, ...), an update that leaves it set and changes it, <c>issuer</c>
    /// or <c>audience</c> needs both of those set, so neither can be cleared while it is set.
    /// Removing the whole config (with <c>ClearJwks</c>) removes it too, so a config created again
    /// keys users on 'sub' until it is set again.
    /// </summary>
    public string? UserKeyClaim { get; init; }

    /// <summary>Removes the user key claim.</summary>
    public bool ClearUserKeyClaim { get; init; }

    internal static JwksConfig ReadJson(JsonInput json)
    {
        var fields = json.Object("JwksConfig");
        return new()
        {
            Audience = fields.Optional("audience", JsonInput.TextOrList),
            Issuer = fields.Optional("issuer", JsonInput.TextOrList),
            Jwks = fields.Optional("jwks", Api.Jwks.ReadJson),
            Ttl = fields.OptionalValue("ttl", JsonInput.Integer),
            Url = fields.Optional("url", JsonInput.Text),
            UserKeyClaim = fields.Optional("user_key_claim", JsonInput.Text),
        };
    }

    internal static void WriteJson(JsonOutput json, JwksConfig value)
    {
        var fields = json.Object("JwksConfig");
        fields.Optional(
            "audience",
            value.Audience,
            value.ClearAudience,
            JsonOutput.List<string>(JsonOutput.Text)
        );
        fields.Optional(
            "issuer",
            value.Issuer,
            value.ClearIssuer,
            JsonOutput.List<string>(JsonOutput.Text)
        );
        fields.Optional("jwks", value.Jwks, Api.Jwks.WriteJson);
        fields.Optional("ttl", value.Ttl, JsonOutput.Integer);
        fields.Optional("url", value.Url, JsonOutput.Text);
        fields.Optional(
            "user_key_claim",
            value.UserKeyClaim,
            value.ClearUserKeyClaim,
            JsonOutput.Text
        );
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("JwksConfig")
            .Add("Audience", Audience)
            .AddFlag("ClearAudience", ClearAudience)
            .Add("Issuer", Issuer)
            .AddFlag("ClearIssuer", ClearIssuer)
            .Add("Jwks", Jwks)
            .Add("Ttl", Ttl)
            .Redact("Url", Url)
            .Add("UserKeyClaim", UserKeyClaim)
            .AddFlag("ClearUserKeyClaim", ClearUserKeyClaim)
            .ToString();
}
