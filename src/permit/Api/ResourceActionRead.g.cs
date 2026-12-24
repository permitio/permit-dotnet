// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.ResourceActions.CreateAsync</c>, <c>permit.ResourceActions.GetAsync</c>,
/// <c>permit.ResourceActions.ListAsync</c> and 1 more.
/// </summary>
public sealed record ResourceActionRead
{
    /// <summary>
    /// Optional dictionary of key-value pairs that can be used to store arbitrary metadata about
    /// this action. To filter a list by them, see <c>ResourceActionListOptions</c>.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>Date and time when the action was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// An optional longer description of what this action represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the environment that the action belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the action.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// A URL-friendly name of the action (i.e: slug). You will be able to query later using this
    /// key instead of the id (UUID) of the action.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>The name of the action.</summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the organization that the action belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>
    /// The name of the action, prefixed by the resource the action is acting upon.
    /// </summary>
    public string PermissionName { get; init; } = "";

    /// <summary>Unique id of the project that the action belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>Unique id of the resource that the action belongs to.</summary>
    public string ResourceId { get; init; } = "";

    /// <summary>
    /// Date and time when the action was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static ResourceActionRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ResourceActionRead");
        return new()
        {
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Description = fields.Optional("description", JsonInput.Text),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            PermissionName = fields.Required("permission_name", JsonInput.Text),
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
        new ModelText("ResourceActionRead")
            .Redact("Attributes", Attributes)
            .Add("CreatedAt", CreatedAt)
            .Add("Description", Description)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("OrganizationId", OrganizationId)
            .Add("PermissionName", PermissionName)
            .Add("ProjectId", ProjectId)
            .Add("ResourceId", ResourceId)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
