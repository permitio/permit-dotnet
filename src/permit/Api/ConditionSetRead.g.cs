// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.ConditionSets.CreateAsync</c>,
/// <c>permit.ConditionSets.GetAncestorsAsync</c>, <c>permit.ConditionSets.GetAsync</c> and 3 more.
/// </summary>
public sealed record ConditionSetRead
{
    /// <summary>
    /// A boolean expression that consists of multiple conditions, with and/or logic.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement> Conditions { get; init; } =
        ReadOnlyDictionary<string, JsonElement>.Empty;

    /// <summary>Date and time when the condition set was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>An optional longer description of the set.</summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the environment that the condition set belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the condition set.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// A unique id by which Permit will identify the condition set. The key will be used as the
    /// generated rego rule name.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>
    /// A descriptive name for the set, i.e: 'US based employees' or 'Users behind VPN'.
    /// </summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the organization that the condition set belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Parent Condition Set.</summary>
    public string? ParentId { get; init; }

    /// <summary>Unique id of the project that the condition set belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>
    /// Set when the policy of this version of the condition set cannot be generated. Until it is
    /// fixed, PDPs keep the policy they last received for the set, if any; a set that was never
    /// applied has none. Null when there is no known issue.
    /// </summary>
    public ConditionSetRenderIssueRead? RenderIssue { get; init; }

    /// <summary>The resource.</summary>
    public ResourceRead? Resource { get; init; }

    /// <summary>For ResourceSets, the id of the base resource.</summary>
    public string? ResourceId { get; init; }

    /// <summary>The type of the set: UserSet or ResourceSet.</summary>
    public ConditionSetType Type { get; init; } = ConditionSetType.Userset;

    /// <summary>
    /// Date and time when the condition set was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static ConditionSetRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ConditionSetRead");
        return new()
        {
            Conditions = fields.Optional(
                "conditions",
                JsonInput.AnyObject
            ) ?? ReadOnlyDictionary<string, JsonElement>.Empty,
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Description = fields.Optional("description", JsonInput.Text),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ParentId = fields.Optional("parent_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            RenderIssue = fields.Optional("render_issue", ConditionSetRenderIssueRead.ReadJson),
            Resource = fields.Optional("resource", ResourceRead.ReadJson),
            ResourceId = fields.Optional("resource_id", JsonInput.Text),
            Type = fields.OptionalValue(
                "type",
                ConditionSetType.ReadJson
            ) ?? ConditionSetType.Userset,
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ConditionSetRead")
            .Add("Conditions", Conditions)
            .Add("CreatedAt", CreatedAt)
            .Add("Description", Description)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("OrganizationId", OrganizationId)
            .Add("ParentId", ParentId)
            .Add("ProjectId", ProjectId)
            .Add("RenderIssue", RenderIssue)
            .Add("Resource", Resource)
            .Add("ResourceId", ResourceId)
            .Add("Type", Type)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
