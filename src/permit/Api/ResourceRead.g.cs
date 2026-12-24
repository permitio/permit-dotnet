// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.Resources.CreateAsync</c>, <c>permit.Resources.GetAsync</c>,
/// <c>permit.Resources.ListAsync</c> and 2 more.
/// </summary>
public sealed record ResourceRead
{
    /// <summary>The action groups.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> ActionGroups { get; init; } =
        ReadOnlyDictionary<string, IReadOnlyList<string>>.Empty;

    /// <summary>
    /// An actions definition block, typically contained within a resource type definition block.
    /// The actions represent the ways you can interact with a protected resource.
    /// </summary>
    public IReadOnlyDictionary<string, ActionBlockRead> Actions { get; init; } =
        ReadOnlyDictionary<string, ActionBlockRead>.Empty;

    /// <summary>
    /// Attributes that each resource of this type defines, and can be used in your ABAC policies.
    /// </summary>
    public IReadOnlyDictionary<string, AttributeBlockRead>? Attributes { get; init; }

    /// <summary>Date and time when the resource was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// An optional longer description of what this resource represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the environment that the resource belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the resource.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// A URL-friendly name of the resource (i.e: slug). You will be able to query later using this
    /// key instead of the id (UUID) of the resource.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>The name of the resource.</summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the organization that the resource belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the resource belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>
    /// Relations to other resources. The key is the relation key, and the value has the related
    /// resource.
    /// </summary>
    public IReadOnlyDictionary<string, RelationBlockRead> Relations { get; init; } =
        ReadOnlyDictionary<string, RelationBlockRead>.Empty;

    /// <summary>
    /// Roles defined on this resource. The key is the role name, and the value contains the role
    /// properties such as granted permissions, etc.
    /// </summary>
    public IReadOnlyDictionary<string, ResourceRoleRead>? Roles { get; init; }

    /// <summary>
    /// Optional dictionary of key-value pairs that can be used to store arbitrary metadata about
    /// this resource. To filter a list by them, see <c>ResourceListOptions</c>.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement>? TypeAttributes { get; init; }

    /// <summary>
    /// Date and time when the resource was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// The [URN](https://en.wikipedia.org/wiki/Uniform_Resource_Name) (Uniform Resource Name) of
    /// the resource.
    /// </summary>
    public string? Urn { get; init; }

    internal static ResourceRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ResourceRead");
        return new()
        {
            ActionGroups = fields.Optional(
                "action_groups",
                JsonInput.Map(JsonInput.List(JsonInput.Text))
            ) ?? ReadOnlyDictionary<string, IReadOnlyList<string>>.Empty,
            Actions = fields.Optional(
                "actions",
                JsonInput.Map(ActionBlockRead.ReadJson)
            ) ?? ReadOnlyDictionary<string, ActionBlockRead>.Empty,
            Attributes = fields.Optional("attributes", JsonInput.Map(AttributeBlockRead.ReadJson)),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Description = fields.Optional("description", JsonInput.Text),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            Relations = fields.Optional(
                "relations",
                JsonInput.Map(RelationBlockRead.ReadJson)
            ) ?? ReadOnlyDictionary<string, RelationBlockRead>.Empty,
            Roles = fields.Optional("roles", JsonInput.Map(ResourceRoleRead.ReadJson)),
            TypeAttributes = fields.Optional("type_attributes", JsonInput.AnyObject),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
            Urn = fields.Optional("urn", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceRead")
            .Add("ActionGroups", ActionGroups)
            .Add("Actions", Actions)
            .Add("Attributes", Attributes)
            .Add("CreatedAt", CreatedAt)
            .Add("Description", Description)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("Relations", Relations)
            .Add("Roles", Roles)
            .Redact("TypeAttributes", TypeAttributes)
            .Add("UpdatedAt", UpdatedAt)
            .Add("Urn", Urn)
            .ToString();
}
