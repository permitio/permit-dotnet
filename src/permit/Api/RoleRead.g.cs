// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.Roles.AssignPermissionsAsync</c>, <c>permit.Roles.CreateAsync</c>,
/// <c>permit.Roles.GetAncestorsAsync</c> and 5 more.
/// </summary>
public sealed record RoleRead
{
    /// <summary>
    /// Optional dictionary of key-value pairs that can be used to store arbitrary metadata about
    /// this role. To filter a list by them, see <c>RoleListOptions</c>.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>Date and time when the role was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// Optional description string explaining what this role represents, or what permissions are
    /// granted to it.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the environment that the role belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>
    /// List of role keys that define what roles this role extends. In other words: this role will
    /// automatically inherit all the permissions of the given roles in this list.
    /// </summary>
    public IReadOnlyList<string>? ExtendedRoles { get; init; }

    /// <summary>
    /// A derived role definition block, typically contained within a role definition. The derived
    /// role is a role that is derived from the role definition.
    /// </summary>
    public DerivedRoleBlockRead? GrantedTo { get; init; }

    /// <summary>Unique id of the role.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// A URL-friendly name of the role (i.e: slug). You will be able to query later using this key
    /// instead of the id (UUID) of the role.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>The name of the role.</summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the organization that the role belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>
    /// List of action keys and action group keys that define what actions this role is permitted to
    /// do.
    /// </summary>
    public IReadOnlyList<string>? Permissions { get; init; }

    /// <summary>Unique id of the project that the role belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>Date and time when the role was last updated/modified (ISO_8601 format).</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static RoleRead ReadJson(JsonInput json)
    {
        var fields = json.Object("RoleRead");
        return new()
        {
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Description = fields.Optional("description", JsonInput.Text),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            ExtendedRoles = fields.Optional("extends", JsonInput.List(JsonInput.Text)),
            GrantedTo = fields.Optional("granted_to", DerivedRoleBlockRead.ReadJson),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            Permissions = fields.Optional("permissions", JsonInput.List(JsonInput.Text)),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RoleRead")
            .Redact("Attributes", Attributes)
            .Add("CreatedAt", CreatedAt)
            .Add("Description", Description)
            .Add("EnvironmentId", EnvironmentId)
            .Add("ExtendedRoles", ExtendedRoles)
            .Add("GrantedTo", GrantedTo)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("OrganizationId", OrganizationId)
            .Add("Permissions", Permissions)
            .Add("ProjectId", ProjectId)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
