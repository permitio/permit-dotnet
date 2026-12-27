// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.ResourceRelations.CreateAsync</c>,
/// <c>permit.ResourceRelations.GetAsync</c> or <c>permit.ResourceRelations.ListAsync</c>.
/// </summary>
public sealed record RelationRead
{
    /// <summary>Date and time when the relation was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// An optional longer description of what this relation represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the environment that the relation belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the relation.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// A URL-friendly name of the relation (i.e: slug). You will be able to query later using this
    /// key instead of the id (UUID) of the relation.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>The name of the relation.</summary>
    public string Name { get; init; } = "";

    /// <summary>The object resource key.</summary>
    public string ObjectResource { get; init; } = "";

    /// <summary>The object resource id.</summary>
    public string ObjectResourceId { get; init; } = "";

    /// <summary>Unique id of the organization that the relation belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the relation belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>The subject resource ID or key.</summary>
    public string SubjectResource { get; init; } = "";

    /// <summary>The subject resource id.</summary>
    public string SubjectResourceId { get; init; } = "";

    /// <summary>
    /// Date and time when the relation was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static RelationRead ReadJson(JsonInput json)
    {
        var fields = json.Object("RelationRead");
        return new()
        {
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Description = fields.Optional("description", JsonInput.Text),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            ObjectResource = fields.Required("object_resource", JsonInput.Text),
            ObjectResourceId = fields.Required("object_resource_id", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            SubjectResource = fields.Required("subject_resource", JsonInput.Text),
            SubjectResourceId = fields.Required("subject_resource_id", JsonInput.Text),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RelationRead")
            .Add("CreatedAt", CreatedAt)
            .Add("Description", Description)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("ObjectResource", ObjectResource)
            .Add("ObjectResourceId", ObjectResourceId)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("SubjectResource", SubjectResource)
            .Add("SubjectResourceId", SubjectResourceId)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
