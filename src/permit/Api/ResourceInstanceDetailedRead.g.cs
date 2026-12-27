// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Returned by <c>permit.ResourceInstances.ListDetailedAsync</c>.</summary>
public sealed record ResourceInstanceDetailedRead
{
    /// <summary>
    /// Arbitrary resource attributes that will be used to enforce attribute-based access control
    /// policies.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>Date and time when the resource instance was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Unique id of the environment that the resource instance belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the resource instance.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// A unique identifier by which Permit will identify the resource instance for permission
    /// checks. You will later pass this identifier to the <c>permit.check()</c> API. A key can be
    /// anything: for example the resource db id, a url slug, a UUID or anything else as long as
    /// it's unique on your end. The resource instance key must be url-friendly.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>Unique id of the organization that the resource instance belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the resource instance belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>The relationships of the resource instance.</summary>
    public IReadOnlyList<RelationshipTupleSummary> Relationships { get; init; } = [];

    /// <summary>
    /// The *key* of the resource (type) of this resource instance. For example: if this resource
    /// instance is the annual budget document, the key of the resource might be <c>document</c>.
    /// </summary>
    public string Resource { get; init; } = "";

    /// <summary>Unique id of the resource.</summary>
    public string ResourceId { get; init; } = "";

    /// <summary>
    /// The *key* of the tenant that this resource belongs to, used to enforce tenant boundaries in
    /// multi-tenant apps.
    /// </summary>
    public string Tenant { get; init; } = "";

    /// <summary>Unique id of the tenant.</summary>
    public string TenantId { get; init; } = "";

    /// <summary>
    /// Date and time when the resource instance was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static ResourceInstanceDetailedRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ResourceInstanceDetailedRead");
        return new()
        {
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            Relationships = fields.Required(
                "relationships",
                JsonInput.List(RelationshipTupleSummary.ReadJson)
            ),
            Resource = fields.Required("resource", JsonInput.Text),
            ResourceId = fields.Required("resource_id", JsonInput.Text),
            Tenant = fields.Required("tenant", JsonInput.Text),
            TenantId = fields.Required("tenant_id", JsonInput.Text),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceInstanceDetailedRead")
            .Redact("Attributes", Attributes)
            .Add("CreatedAt", CreatedAt)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("Relationships", Relationships)
            .Add("Resource", Resource)
            .Add("ResourceId", ResourceId)
            .Add("Tenant", Tenant)
            .Add("TenantId", TenantId)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
