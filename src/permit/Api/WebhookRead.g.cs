// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ElementsConfigRead"/>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record WebhookRead
{
    /// <summary>Date and time when the webhook was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Unique id of the environment that the webhook belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the webhook.</summary>
    public string Id { get; init; } = "";

    /// <summary>Unique id of the organization that the webhook belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the webhook belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>The type.</summary>
    public WebhookType Type { get; init; }

    /// <summary>
    /// Date and time when the webhook was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>The url to POST the webhook to.</summary>
    public string Url { get; init; } = "";

    internal static WebhookRead ReadJson(JsonInput json)
    {
        var fields = json.Object("WebhookRead");
        return new()
        {
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            Type = fields.Required("type", WebhookType.ReadJson),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
            Url = fields.Required("url", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("WebhookRead")
            .Add("CreatedAt", CreatedAt)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("Type", Type)
            .Add("UpdatedAt", UpdatedAt)
            .Redact("Url", Url)
            .ToString();
}
