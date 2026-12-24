// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ProxyConfigCreate"/> or <see cref="ProxyConfigRead"/>.</summary>
public sealed record MappingRule
{
    /// <summary>The action to match against the request action.</summary>
    public string? Action { get; init; }

    /// <summary>The headers to match against the request headers.</summary>
    public IReadOnlyDictionary<string, string>? Headers { get; init; }

    /// <summary>The HTTP method to match against the request method.</summary>
    public required MappingRuleHttpMethod HttpMethod { get; init; }

    /// <summary>
    /// The priority of the mapping rule. The higher the priority, the higher the precedence.
    /// </summary>
    public long? Priority { get; init; }

    /// <summary>The resource to match against the request resource.</summary>
    public required string Resource { get; init; }

    /// <summary>The URL to match against the request URL.</summary>
    public required string Url { get; init; }

    /// <summary>The URL type to match against the request URL can be, 'regex' or none.</summary>
    public MappingRuleUrlType? UrlType { get; init; }

    internal static MappingRule ReadJson(JsonInput json)
    {
        var fields = json.Object("MappingRule");
        return new()
        {
            Action = fields.Optional("action", JsonInput.Text),
            Headers = fields.Optional("headers", JsonInput.Map(JsonInput.Text)),
            HttpMethod = fields.Required("http_method", MappingRuleHttpMethod.ReadJson),
            Priority = fields.OptionalValue("priority", JsonInput.Integer),
            Resource = fields.Required("resource", JsonInput.Text),
            Url = fields.Required("url", JsonInput.Text),
            UrlType = fields.OptionalValue("url_type", MappingRuleUrlType.ReadJson),
        };
    }

    internal static void WriteJson(JsonOutput json, MappingRule value)
    {
        var fields = json.Object("MappingRule");
        fields.Optional("action", value.Action, JsonOutput.Text);
        fields.Optional("headers", value.Headers, JsonOutput.Map<string>(JsonOutput.Text));
        fields.Required("http_method", value.HttpMethod, MappingRuleHttpMethod.WriteJson);
        fields.Optional("priority", value.Priority, JsonOutput.Integer);
        fields.Required("resource", value.Resource, JsonOutput.Text);
        fields.Required("url", value.Url, JsonOutput.Text);
        fields.Optional("url_type", value.UrlType, MappingRuleUrlType.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("MappingRule")
            .Add("Action", Action)
            .Redact("Headers", Headers)
            .Add("HttpMethod", HttpMethod)
            .Add("Priority", Priority)
            .Add("Resource", Resource)
            .Redact("Url", Url)
            .Add("UrlType", UrlType)
            .ToString();
}
