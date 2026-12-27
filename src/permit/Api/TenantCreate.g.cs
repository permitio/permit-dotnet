// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.Tenants.BulkCreateAsync</c> or <c>permit.Tenants.CreateAsync</c>.
/// </summary>
public sealed record TenantCreate
{
    /// <summary>
    /// Arbitrary tenant attributes that will be used to enforce attribute-based access control
    /// policies.
    /// </summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>An optional longer description of the tenant.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// A unique id by which Permit will identify the tenant. The tenant key must be url-friendly
    /// (slugified).
    /// </summary>
    public required string Key { get; init; }

    /// <summary>A descriptive name for the tenant.</summary>
    public required string Name { get; init; }

    internal static void WriteJson(JsonOutput json, TenantCreate value)
    {
        var fields = json.Object("TenantCreate");
        fields.Optional("attributes", value.Attributes, JsonOutput.StoredObject);
        fields.Optional("description", value.Description, JsonOutput.Text);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("name", value.Name, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("TenantCreate")
            .Redact("Attributes", Attributes)
            .Add("Description", Description)
            .Add("Key", Key)
            .Add("Name", Name)
            .ToString();
}
