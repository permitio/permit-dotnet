// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ProxyConfigs.UpdateAsync</c>.</summary>
public sealed record ProxyConfigUpdate
{
    /// <summary>
    /// Proxy config auth mechanism will define the authentication mechanism that will be used to
    /// authenticate the request.
    /// </summary>
    /// <remarks>
    /// <para>Bearer injects the secret into the Authorization header as a Bearer token.</para>
    /// <para>Basic injects the secret into the Authorization header as a Basic
    /// user:password.</para>
    /// <para>Headers injects plain headers into the request.</para>
    /// </remarks>
    public AuthMechanism? AuthMechanism { get; init; }

    /// <summary>
    /// Removes the auth mechanism. A null <see cref="AuthMechanism"/> alone changes nothing.
    /// </summary>
    public bool ClearAuthMechanism { get; init; }

    /// <summary>
    /// Proxy config mapping rules, with optional should_delete flag to indicate deletion.
    /// </summary>
    public IReadOnlyList<MappingRuleUpdate>? MappingRules { get; init; }

    /// <summary>The name of the proxy config, for example: 'Stripe API'.</summary>
    public string? Name { get; init; }

    /// <summary>
    /// Proxy config secret is set to enable the Permit Proxy to make proxied requests to the
    /// backend service. Responses carry it to a caller who may update the proxy config, and as
    /// <c>********</c> to any other; sending <c>********</c> back in an update keeps the stored
    /// secret, so <c>********</c> itself cannot be set as the secret.
    /// </summary>
    public ProxyConfigSecret? Secret { get; init; }

    /// <summary>Removes the secret. A null <see cref="Secret"/> alone changes nothing.</summary>
    public bool ClearSecret { get; init; }

    internal static void WriteJson(JsonOutput json, ProxyConfigUpdate value)
    {
        var fields = json.Object("ProxyConfigUpdate");
        fields.Optional(
            "auth_mechanism",
            ProxyConfigSecret.MechanismFor(value.Secret, value.AuthMechanism),
            value.ClearAuthMechanism,
            Api.AuthMechanism.WriteJson
        );
        fields.Optional(
            "mapping_rules",
            value.MappingRules,
            JsonOutput.List<MappingRuleUpdate>(MappingRuleUpdate.WriteJson)
        );
        fields.Optional("name", value.Name, JsonOutput.Text);
        fields.Optional("secret", value.Secret, value.ClearSecret, ProxyConfigSecret.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ProxyConfigUpdate")
            .Add("AuthMechanism", AuthMechanism)
            .AddFlag("ClearAuthMechanism", ClearAuthMechanism)
            .Add("MappingRules", MappingRules)
            .Add("Name", Name)
            .Add("Secret", Secret)
            .AddFlag("ClearSecret", ClearSecret)
            .ToString();
}
