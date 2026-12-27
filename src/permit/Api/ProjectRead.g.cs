// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.Projects.CreateAsync</c>, <c>permit.Projects.GetAsync</c>,
/// <c>permit.Projects.ListAsync</c> and 1 more.
/// </summary>
public sealed record ProjectRead
{
    /// <summary>The id of the policy repo to use for this project.</summary>
    public string? ActivePolicyRepoId { get; init; }

    /// <summary>Date and time when the project was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>A longer description outlining the project objectives.</summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the project.</summary>
    public string Id { get; init; } = "";

    /// <summary>
    /// A URL-friendly name of the project (i.e: slug). You will be able to query later using this
    /// key instead of the id (UUID) of the project.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>The name of the project.</summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the organization that the project belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>The settings for this project.</summary>
    public IReadOnlyDictionary<string, JsonElement>? Settings { get; init; }

    /// <summary>
    /// Date and time when the project was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// Optional namespace for URNs. If empty, URNs will be generated from project key.
    /// </summary>
    public string? UrnNamespace { get; init; }

    internal static ProjectRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ProjectRead");
        return new()
        {
            ActivePolicyRepoId = fields.Optional("active_policy_repo_id", JsonInput.Text),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Description = fields.Optional("description", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            Settings = fields.Optional("settings", JsonInput.AnyObject),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
            UrnNamespace = fields.Optional("urn_namespace", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ProjectRead")
            .Add("ActivePolicyRepoId", ActivePolicyRepoId)
            .Add("CreatedAt", CreatedAt)
            .Add("Description", Description)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("OrganizationId", OrganizationId)
            .Redact("Settings", Settings)
            .Add("UpdatedAt", UpdatedAt)
            .Add("UrnNamespace", UrnNamespace)
            .ToString();
}
