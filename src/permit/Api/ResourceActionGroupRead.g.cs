// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.ResourceActionGroups.CreateAsync</c>,
/// <c>permit.ResourceActionGroups.GetAsync</c>, <c>permit.ResourceActionGroups.ListAsync</c> and 1
/// more.
/// </summary>
public sealed record ResourceActionGroupRead
{
    /// <summary>The actions.</summary>
    public IReadOnlyList<string> Actions { get; init; } = [];

    /// <summary>
    /// Optional dictionary of key-value pairs that can be used to store arbitrary metadata about
    /// this action group. To filter a list by them, see <c>ResourceActionGroupListOptions</c>.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>Date and time when the action group was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// An optional longer description of what this action group represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the environment that the action group belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the action group.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// A URL-friendly name of the action group (i.e: slug). You will be able to query later using
    /// this key instead of the id (UUID) of the action group.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>The name of the action group.</summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the organization that the action group belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the action group belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>Unique id of the resource that the action group belongs to.</summary>
    public string ResourceId { get; init; } = "";

    /// <summary>
    /// Date and time when the action group was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static ResourceActionGroupRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ResourceActionGroupRead");
        return new()
        {
            Actions = fields.Optional("actions", JsonInput.List(JsonInput.Text)) ?? [],
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Description = fields.Optional("description", JsonInput.Text),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            ResourceId = fields.Required("resource_id", JsonInput.Text),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceActionGroupRead")
            .Add("Actions", Actions)
            .Redact("Attributes", Attributes)
            .Add("CreatedAt", CreatedAt)
            .Add("Description", Description)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("ResourceId", ResourceId)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
