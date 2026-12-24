// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.ProxyConfigs.CreateAsync</c>, <c>permit.ProxyConfigs.GetAsync</c>,
/// <c>permit.ProxyConfigs.ListAsync</c> and 1 more.
/// </summary>
public sealed record ProxyConfigRead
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

    /// <summary>Date and time when the proxy config was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Unique id of the environment that the proxy config belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the proxy config.</summary>
    public string Id { get; init; } = "";

    /// <summary>The key of the proxy config.</summary>
    public string Key { get; init; } = "";

    /// <summary>
    /// Proxy config mapping rules will include the rules that will be used to map the request to
    /// the backend service by a URL and a http method.
    /// </summary>
    public IReadOnlyList<MappingRule> MappingRules { get; init; } = [];

    /// <summary>The name of the proxy config, for example: 'Stripe API'.</summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the organization that the proxy config belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the proxy config belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>
    /// Proxy config secret is set to enable the Permit Proxy to make proxied requests to the
    /// backend service. Responses carry it to a caller who may update the proxy config, and as
    /// <c>********</c> to any other; sending <c>********</c> back in an update keeps the stored
    /// secret, so <c>********</c> itself cannot be set as the secret.
    /// </summary>
    public ProxyConfigSecret? Secret { get; init; }

    /// <summary>
    /// Date and time when the proxy config was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static ProxyConfigRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ProxyConfigRead");
        return new()
        {
            AuthMechanism = fields.OptionalValue("auth_mechanism", Api.AuthMechanism.ReadJson),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            MappingRules = fields.Optional(
                "mapping_rules",
                JsonInput.List(MappingRule.ReadJson)
            ) ?? [],
            Name = fields.Required("name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            Secret = fields.Optional("secret", ProxyConfigSecret.ReadJson, mustExist: true),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ProxyConfigRead")
            .Add("AuthMechanism", AuthMechanism)
            .Add("CreatedAt", CreatedAt)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("MappingRules", MappingRules)
            .Add("Name", Name)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("Secret", Secret)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
