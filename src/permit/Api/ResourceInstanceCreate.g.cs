// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.ResourceInstances.BulkReplaceAsync</c> or
/// <c>permit.ResourceInstances.CreateAsync</c>.
/// </summary>
public sealed record ResourceInstanceCreate
{
    /// <summary>
    /// The attributes of the object, for attribute-based rules. Permit uses the name <c>type</c>
    /// itself. Do not use it for an attribute of a resource.
    /// </summary>
    /// <remarks>
    /// <para>Arbitrary resource attributes that will be used to enforce attribute-based access
    /// control policies.</para>
    /// <para>The client refuses a number of 2^64 or more. Send it as a text.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>
    /// A unique identifier by which Permit will identify the resource instance for permission
    /// checks. You will later pass this identifier to the <c>permit.check()</c> API. A key can be
    /// anything: for example the resource db id, a url slug, a UUID or anything else as long as
    /// it's unique on your end. The resource instance key must be url-friendly.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>
    /// The *key* of the resource (type) of this resource instance. For example: if this resource
    /// instance is the annual budget document, the key of the resource might be <c>document</c>.
    /// </summary>
    public required string Resource { get; init; }

    /// <summary>
    /// The *key* of the tenant that this resource belongs to, used to enforce tenant boundaries in
    /// multi-tenant apps.
    /// </summary>
    public required string Tenant { get; init; }

    internal static void WriteJson(JsonOutput json, ResourceInstanceCreate value)
    {
        var fields = json.Object("ResourceInstanceCreate");
        fields.Optional("attributes", value.Attributes, JsonOutput.StoredObject);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("resource", value.Resource, JsonOutput.Text);
        fields.Required("tenant", value.Tenant, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceInstanceCreate")
            .Redact("Attributes", Attributes)
            .Add("Key", Key)
            .Add("Resource", Resource)
            .Add("Tenant", Tenant)
            .ToString();
}
