// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.RelationshipTuples.CreateAsync</c> or
/// <c>permit.RelationshipTuples.ListAsync</c>.
/// </summary>
public sealed record RelationshipTupleRead
{
    /// <summary>Date and time when the relationship tuple was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Unique id of the environment that the relationship tuple belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the relationship tuple.</summary>
    public string Id { get; init; } = "";

    /// <summary>Resource_key:resource_instance_key of the object.</summary>
    public string ObjectKey { get; init; } = "";

    /// <summary>Unique id of the object (null = all resources of this type).</summary>
    public string? ObjectId { get; init; }

    /// <summary>Unique id of the organization that the relationship tuple belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the relationship tuple belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>Key of the assigned relation.</summary>
    public string Relation { get; init; } = "";

    /// <summary>Unique id of the relation.</summary>
    public string RelationId { get; init; } = "";

    /// <summary>Resource_key:resource_instance_key of the subject.</summary>
    public string Subject { get; init; } = "";

    /// <summary>Unique id of the subject.</summary>
    public string SubjectId { get; init; } = "";

    /// <summary>The tenant the relationship tuple is associated with.</summary>
    public string Tenant { get; init; } = "";

    /// <summary>Unique id of the tenant.</summary>
    public string TenantId { get; init; } = "";

    /// <summary>
    /// Date and time when the relationship tuple was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static RelationshipTupleRead ReadJson(JsonInput json)
    {
        var fields = json.Object("RelationshipTupleRead");
        return new()
        {
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            ObjectKey = fields.Required("object", JsonInput.Text),
            ObjectId = fields.Optional("object_id", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            Relation = fields.Required("relation", JsonInput.Text),
            RelationId = fields.Required("relation_id", JsonInput.Text),
            Subject = fields.Required("subject", JsonInput.Text),
            SubjectId = fields.Required("subject_id", JsonInput.Text),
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
        new ModelText("RelationshipTupleRead")
            .Add("CreatedAt", CreatedAt)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("ObjectKey", ObjectKey)
            .Add("ObjectId", ObjectId)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("Relation", Relation)
            .Add("RelationId", RelationId)
            .Add("Subject", Subject)
            .Add("SubjectId", SubjectId)
            .Add("Tenant", Tenant)
            .Add("TenantId", TenantId)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
