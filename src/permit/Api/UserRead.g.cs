// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.Tenants.AddUserAsync</c>, <c>permit.Tenants.ListTenantUsersAsync</c>,
/// <c>permit.UserInvites.ApproveAsync</c> and 5 more.
/// </summary>
public sealed record UserRead
{
    /// <summary>The associated tenants.</summary>
    public IReadOnlyList<UserInTenant> AssociatedTenants { get; init; } = [];

    /// <summary>
    /// Arbitrary user attributes that will be used to enforce attribute-based access control
    /// policies.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>Date and time when the user was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// The email of the user. Two users can have the same one: only the key is unique.
    /// </summary>
    public string? Email { get; init; }

    /// <summary>Unique id of the environment that the user belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>First name of the user.</summary>
    public string? FirstName { get; init; }

    /// <summary>Unique id of the user.</summary>
    public string Id { get; init; } = "";

    /// <summary>A unique id by which Permit will identify the user for permission checks.</summary>
    public string Key { get; init; } = "";

    /// <summary>Last name of the user.</summary>
    public string? LastName { get; init; }

    /// <summary>Unique id of the organization that the user belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the user belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>
    /// The roles in tenants. The API has deprecated this list: <c>AssociatedTenants</c> has the
    /// same roles. For those on resource instances, use
    /// <c>permit.Users.ListAllAssignedRolesAsync</c>.
    /// </summary>
    public IReadOnlyList<UserRole> Roles { get; init; } = [];

    /// <summary>Date and time when the user was last updated/modified (ISO_8601 format).</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static UserRead ReadJson(JsonInput json)
    {
        var fields = json.Object("UserRead");
        return new()
        {
            AssociatedTenants = fields.Optional(
                "associated_tenants",
                JsonInput.List(UserInTenant.ReadJson)
            ) ?? [],
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Email = fields.Optional("email", JsonInput.Text),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            FirstName = fields.Optional("first_name", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            LastName = fields.Optional("last_name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            Roles = fields.Optional("roles", JsonInput.List(UserRole.ReadJson)) ?? [],
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserRead")
            .Add("AssociatedTenants", AssociatedTenants)
            .Redact("Attributes", Attributes)
            .Add("CreatedAt", CreatedAt)
            .Redact("Email", Email)
            .Add("EnvironmentId", EnvironmentId)
            .Redact("FirstName", FirstName)
            .Add("Id", Id)
            .Add("Key", Key)
            .Redact("LastName", LastName)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("Roles", Roles)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
