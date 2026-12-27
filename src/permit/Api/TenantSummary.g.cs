// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="RelationshipTupleDetailedRead"/>.</summary>
public sealed record TenantSummary
{
    /// <summary>
    /// Arbitrary tenant attributes that will be used to enforce attribute-based access control
    /// policies.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>An optional longer description of the tenant.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// A unique id by which Permit will identify the tenant. The tenant key must be url-friendly
    /// (slugified).
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>A descriptive name for the tenant.</summary>
    public string Name { get; init; } = "";

    internal static TenantSummary ReadJson(JsonInput json)
    {
        var fields = json.Object("TenantSummary");
        return new()
        {
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            Description = fields.Optional("description", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("TenantSummary")
            .Redact("Attributes", Attributes)
            .Add("Description", Description)
            .Add("Key", Key)
            .Add("Name", Name)
            .ToString();
}
