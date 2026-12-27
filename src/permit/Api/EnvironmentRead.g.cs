// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.Environments.CopyAsync</c>, <c>permit.Environments.CreateAsync</c>,
/// <c>permit.Environments.GetAsync</c> and 2 more.
/// </summary>
public sealed record EnvironmentRead
{
    /// <summary>Date and time when the environment was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>When using gitops feature, an optional branch name for the environment.</summary>
    public string? CustomBranchName { get; init; }

    /// <summary>An optional longer description of the environment.</summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the environment.</summary>
    public string Id { get; init; } = "";

    /// <summary>Jwks for element frontend only login.</summary>
    public JwksConfig? Jwks { get; init; }

    /// <summary>
    /// Read-only. Which of <c>jwks.issuer</c> and <c>jwks.audience</c> this environment leaves
    /// unset: Elements login takes each of those from the token itself, so it checks nothing, and
    /// any application whose tokens the same JWKS signs can log in. On a JWKS that must pin both
    /// (Firebase Auth's always; a shared IdP host, such as Entra ID or Google, once the deployment
    /// refuses unpinned shared configs) Elements login and invite approval are refused instead.
    /// Empty when both are set or no JWKS is configured.
    /// </summary>
    public IReadOnlyList<string>? JwksUnpinned { get; init; }

    /// <summary>
    /// A URL-friendly name of the environment (i.e: slug). You will be able to query later using
    /// this key instead of the id (UUID) of the environment.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>The name of the environment.</summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the organization that the environment belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the environment belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>The settings for this environment.</summary>
    public IReadOnlyDictionary<string, JsonElement>? Settings { get; init; }

    /// <summary>
    /// Date and time when the environment was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// Only <c>permit.Environments.GetAsync</c>, <c>permit.Environments.ListAllAsync</c> and
    /// <c>permit.Environments.ListAsync</c> return it.
    /// </summary>
    public string? EmailConfiguration { get; init; }

    internal static EnvironmentRead ReadJson(JsonInput json)
    {
        var fields = json.Object("EnvironmentRead");
        return new()
        {
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            CustomBranchName = fields.Optional("custom_branch_name", JsonInput.Text),
            Description = fields.Optional("description", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Jwks = fields.Optional("jwks", JwksConfig.ReadJson),
            JwksUnpinned = fields.Optional("jwks_unpinned", JsonInput.List(JsonInput.Text)),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            Settings = fields.Optional("settings", JsonInput.AnyObject),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
            EmailConfiguration = fields.Optional("email_configuration", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("EnvironmentRead")
            .Add("CreatedAt", CreatedAt)
            .Add("CustomBranchName", CustomBranchName)
            .Add("Description", Description)
            .Add("Id", Id)
            .Add("Jwks", Jwks)
            .Add("JwksUnpinned", JwksUnpinned)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Redact("Settings", Settings)
            .Add("UpdatedAt", UpdatedAt)
            .Add("EmailConfiguration", EmailConfiguration)
            .ToString();
}
