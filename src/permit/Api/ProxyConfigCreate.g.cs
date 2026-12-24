// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ProxyConfigs.CreateAsync</c>.</summary>
public sealed record ProxyConfigCreate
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
    /// Creates the proxy config without an auth mechanism, which a null <c>Secret</c> needs.
    /// </summary>
    public bool ClearAuthMechanism { get; init; }

    /// <summary>
    /// The key of the proxy config. It can hold letters, digits, <c>-</c> and <c>_</c>.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>
    /// Proxy config mapping rules will include the rules that will be used to map the request to
    /// the backend service by a URL and a http method.
    /// </summary>
    public IReadOnlyList<MappingRule>? MappingRules { get; init; }

    /// <summary>The name of the proxy config, for example: 'Stripe API'.</summary>
    public required string Name { get; init; }

    /// <summary>
    /// Proxy config secret is set to enable the Permit Proxy to make proxied requests to the
    /// backend service. Responses carry it to a caller who may update the proxy config, and as
    /// <c>********</c> to any other; sending <c>********</c> back in an update keeps the stored
    /// secret, so <c>********</c> itself cannot be set as the secret.
    /// </summary>
    /// <remarks>Null stands for no value.</remarks>
    public required ProxyConfigSecret? Secret { get; init; }

    internal static void WriteJson(JsonOutput json, ProxyConfigCreate value)
    {
        var fields = json.Object("ProxyConfigCreate");
        fields.Optional(
            "auth_mechanism",
            ProxyConfigSecret.MechanismFor(value.Secret, value.AuthMechanism),
            value.ClearAuthMechanism,
            Api.AuthMechanism.WriteJson
        );
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Optional(
            "mapping_rules",
            value.MappingRules,
            JsonOutput.List<MappingRule>(MappingRule.WriteJson)
        );
        fields.Required("name", value.Name, JsonOutput.Text);
        fields.RequiredOrNull("secret", value.Secret, ProxyConfigSecret.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ProxyConfigCreate")
            .Add("AuthMechanism", AuthMechanism)
            .AddFlag("ClearAuthMechanism", ClearAuthMechanism)
            .Add("Key", Key)
            .Add("MappingRules", MappingRules)
            .Add("Name", Name)
            .Add("Secret", Secret)
            .ToString();
}
