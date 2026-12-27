// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.RoleAssignments.AssignAsync</c>, <c>permit.RoleAssignments.ListAsync</c>,
/// <c>permit.RoleAssignments.UnassignAsync</c> and 2 more.
/// </summary>
public sealed record RoleAssignmentRead
{
    /// <summary>Date and time when the role assignment was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Unique id of the environment that the role assignment belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the role assignment.</summary>
    public string Id { get; init; } = "";

    /// <summary>Unique id of the organization that the role assignment belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the role assignment belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>The resource instance the role is associated with.</summary>
    public string? ResourceInstance { get; init; }

    /// <summary>Unique id of the resource instance.</summary>
    public string? ResourceInstanceId { get; init; }

    /// <summary>The role that is assigned.</summary>
    public string Role { get; init; } = "";

    /// <summary>Unique id of the role.</summary>
    public string RoleId { get; init; } = "";

    /// <summary>The tenant the role is associated with.</summary>
    public string? Tenant { get; init; }

    /// <summary>Unique id of the tenant.</summary>
    public string TenantId { get; init; } = "";

    /// <summary>The user the role is assigned to.</summary>
    public string User { get; init; } = "";

    /// <summary>Unique id of the user.</summary>
    public string UserId { get; init; } = "";

    internal static RoleAssignmentRead ReadJson(JsonInput json)
    {
        var fields = json.Object("RoleAssignmentRead");
        return new()
        {
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            ResourceInstance = fields.Optional("resource_instance", JsonInput.Text),
            ResourceInstanceId = fields.Optional("resource_instance_id", JsonInput.Text),
            Role = fields.Required("role", JsonInput.Text),
            RoleId = fields.Required("role_id", JsonInput.Text),
            Tenant = fields.Optional("tenant", JsonInput.Text),
            TenantId = fields.Required("tenant_id", JsonInput.Text),
            User = fields.Required("user", JsonInput.Text),
            UserId = fields.Required("user_id", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RoleAssignmentRead")
            .Add("CreatedAt", CreatedAt)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("ResourceInstance", ResourceInstance)
            .Add("ResourceInstanceId", ResourceInstanceId)
            .Add("Role", Role)
            .Add("RoleId", RoleId)
            .Add("Tenant", Tenant)
            .Add("TenantId", TenantId)
            .Add("User", User)
            .Add("UserId", UserId)
            .ToString();
}
