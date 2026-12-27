// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.UserInvites.CreateAsync</c>, <c>permit.UserInvites.GetAsync</c>,
/// <c>permit.UserInvites.ListAsync</c> and 1 more.
/// </summary>
public sealed record UserInviteRead
{
    /// <summary>Date and time when the invite was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>The email of the user that is being invited.</summary>
    public string Email { get; init; } = "";

    /// <summary>Unique id of the environment that the invite belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>The first name of the user that is being invited.</summary>
    public string? FirstName { get; init; }

    /// <summary>Unique id of the invite.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// The key of the user that is being invited. When set before approval, only a user JWT
    /// carrying this user key can approve the invite through the Elements approve route; when
    /// unset, the JWT's verified email must match the invite's.
    /// </summary>
    public string? Key { get; init; }

    /// <summary>The last name of the user that is being invited.</summary>
    public string? LastName { get; init; }

    /// <summary>Unique id of the organization that the invite belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the invite belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>The resource instance id of the user that is being invited.</summary>
    public string? ResourceInstanceId { get; init; }

    /// <summary>The role of the user that is being invited.</summary>
    public string RoleId { get; init; } = "";

    /// <summary>The status of the user invite.</summary>
    public UserInviteStatus Status { get; init; }

    /// <summary>The tenant id of the user that is being invited.</summary>
    public string TenantId { get; init; } = "";

    /// <summary>
    /// Date and time when the invite was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static UserInviteRead ReadJson(JsonInput json)
    {
        var fields = json.Object("UserInviteRead");
        return new()
        {
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Email = fields.Required("email", JsonInput.Text),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            FirstName = fields.Optional("first_name", JsonInput.Text, mustExist: true),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Optional("key", JsonInput.Text, mustExist: true),
            LastName = fields.Optional("last_name", JsonInput.Text, mustExist: true),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            ResourceInstanceId = fields.Optional(
                "resource_instance_id",
                JsonInput.Text,
                mustExist: true
            ),
            RoleId = fields.Required("role_id", JsonInput.Text),
            Status = fields.Required("status", UserInviteStatus.ReadJson),
            TenantId = fields.Required("tenant_id", JsonInput.Text),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserInviteRead")
            .Add("CreatedAt", CreatedAt)
            .Redact("Email", Email)
            .Add("EnvironmentId", EnvironmentId)
            .Redact("FirstName", FirstName)
            .Add("Id", Id)
            .Add("Key", Key)
            .Redact("LastName", LastName)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("ResourceInstanceId", ResourceInstanceId)
            .Add("RoleId", RoleId)
            .Add("Status", Status)
            .Add("TenantId", TenantId)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
