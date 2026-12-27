// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.Tenants.CreateAsync</c>, <c>permit.Tenants.GetAsync</c>,
/// <c>permit.Tenants.ListAsync</c> and 1 more.
/// </summary>
public sealed record TenantRead
{
    /// <summary>
    /// Arbitrary tenant attributes that will be used to enforce attribute-based access control
    /// policies.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>Date and time when the tenant was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>An optional longer description of the tenant.</summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the environment that the tenant belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the tenant.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// A unique id by which Permit will identify the tenant. The tenant key must be url-friendly
    /// (slugified).
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>
    /// When the tenant was created. The API never updates it, so it does not say when the tenant
    /// was last used.
    /// </summary>
    public DateTimeOffset LastActionAt { get; init; }

    /// <summary>A descriptive name for the tenant.</summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the organization that the tenant belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the tenant belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>
    /// Date and time when the tenant was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static TenantRead ReadJson(JsonInput json)
    {
        var fields = json.Object("TenantRead");
        return new()
        {
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Description = fields.Optional("description", JsonInput.Text),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            LastActionAt = fields.Required("last_action_at", JsonInput.Time),
            Name = fields.Required("name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("TenantRead")
            .Redact("Attributes", Attributes)
            .Add("CreatedAt", CreatedAt)
            .Add("Description", Description)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("LastActionAt", LastActionAt)
            .Add("Name", Name)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
