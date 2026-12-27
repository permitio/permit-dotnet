// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.RoleAssignments.ListAsync</c> or
/// <c>permit.RoleAssignments.ListDetailedAsync</c>.
/// </summary>
public sealed record RoleAssignmentDetailedRead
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

    /// <summary>The resource instance.</summary>
    public RoleAssignmentResourceInstance? ResourceInstance { get; init; }

    /// <summary>The role that is assigned.</summary>
    public RoleAssignmentRole Role { get; init; } = new();

    /// <summary>The tenant the role is associated with.</summary>
    public RoleAssignmentTenant Tenant { get; init; } = new();

    /// <summary>The user the role is assigned to.</summary>
    public RoleAssignmentUser User { get; init; } = new();

    internal static RoleAssignmentDetailedRead ReadJson(JsonInput json)
    {
        var fields = json.Object("RoleAssignmentDetailedRead");
        return new()
        {
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            ResourceInstance = fields.Optional(
                "resource_instance",
                RoleAssignmentResourceInstance.ReadJson
            ),
            Role = fields.Required("role", RoleAssignmentRole.ReadJson),
            Tenant = fields.Required("tenant", RoleAssignmentTenant.ReadJson),
            User = fields.Required("user", RoleAssignmentUser.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RoleAssignmentDetailedRead")
            .Add("CreatedAt", CreatedAt)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("ResourceInstance", ResourceInstance)
            .Add("Role", Role)
            .Add("Tenant", Tenant)
            .Add("User", User)
            .ToString();
}
