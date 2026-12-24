// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.ResourceAttributes.CreateAsync</c>,
/// <c>permit.ResourceAttributes.GetAsync</c>, <c>permit.ResourceAttributes.ListAsync</c> and 5
/// more.
/// </summary>
public sealed record ResourceAttributeRead
{
    /// <summary>Whether the attribute is built-in, and managed by the Permit system.</summary>
    public bool BuiltIn { get; init; }

    /// <summary>Date and time when the attribute was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// An optional longer description of what this attribute represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the environment that the attribute belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the attribute.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// A URL-friendly name of the attribute (i.e: slug). You will be able to query later using this
    /// key instead of the id (UUID) of the attribute.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>Unique id of the organization that the attribute belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the attribute belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>Unique id of the resource that the attribute belongs to.</summary>
    public string ResourceId { get; init; } = "";

    /// <summary>
    /// A URL-friendly name of the resource (i.e: slug). You will be able to query later using this
    /// key instead of the id (UUID) of the resource.
    /// </summary>
    public string ResourceKey { get; init; } = "";

    /// <summary>
    /// The type of the attribute: <c>bool</c>, <c>number</c> (ints, floats), <c>time</c> (a
    /// timestamp), <c>string</c>, <c>json</c>, <c>array</c>, <c>object</c> or <c>object_array</c>.
    /// </summary>
    public AttributeType Type { get; init; }

    /// <summary>
    /// Date and time when the attribute was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static ResourceAttributeRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ResourceAttributeRead");
        return new()
        {
            BuiltIn = fields.Required("built_in", JsonInput.Boolean),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Description = fields.Optional("description", JsonInput.Text),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            ResourceId = fields.Required("resource_id", JsonInput.Text),
            ResourceKey = fields.Required("resource_key", JsonInput.Text),
            Type = fields.Required("type", AttributeType.ReadJson),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceAttributeRead")
            .Add("BuiltIn", BuiltIn)
            .Add("CreatedAt", CreatedAt)
            .Add("Description", Description)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("ResourceId", ResourceId)
            .Add("ResourceKey", ResourceKey)
            .Add("Type", Type)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
