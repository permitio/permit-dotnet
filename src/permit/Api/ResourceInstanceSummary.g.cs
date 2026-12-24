// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="RelationshipTupleDetailedRead"/>.</summary>
public sealed record ResourceInstanceSummary
{
    /// <summary>
    /// Arbitrary resource attributes that will be used to enforce attribute-based access control
    /// policies.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>
    /// A unique identifier by which Permit will identify the resource instance for permission
    /// checks. You will later pass this identifier to the <c>permit.check()</c> API. A key can be
    /// anything: for example the resource db id, a url slug, a UUID or anything else as long as
    /// it's unique on your end. The resource instance key must be url-friendly.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>
    /// The *key* of the resource (type) of this resource instance. For example: if this resource
    /// instance is the annual budget document, the key of the resource might be <c>document</c>.
    /// </summary>
    public string Resource { get; init; } = "";

    /// <summary>
    /// The *key* of the tenant that this resource belongs to, used to enforce tenant boundaries in
    /// multi-tenant apps.
    /// </summary>
    public string Tenant { get; init; } = "";

    internal static ResourceInstanceSummary ReadJson(JsonInput json)
    {
        var fields = json.Object("ResourceInstanceSummary");
        return new()
        {
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            Key = fields.Required("key", JsonInput.Text),
            Resource = fields.Required("resource", JsonInput.Text),
            Tenant = fields.Required("tenant", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceInstanceSummary")
            .Redact("Attributes", Attributes)
            .Add("Key", Key)
            .Add("Resource", Resource)
            .Add("Tenant", Tenant)
            .ToString();
}
