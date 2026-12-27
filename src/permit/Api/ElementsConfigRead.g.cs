// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.ElementsConfigs.CreateAsync</c>, <c>permit.ElementsConfigs.GetAsync</c>,
/// <c>permit.ElementsConfigs.ListAsync</c> and 1 more.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record ElementsConfigRead
{
    /// <summary>Date and time when the elements_config was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>The type of the elements interface, e.g: user management.</summary>
    public ElementsType ElementsType { get; init; }

    /// <summary>
    /// Whether to send email notifications to users using your Email Provider you set.
    /// </summary>
    public bool EmailNotifications { get; init; }

    /// <summary>Unique id of the environment that the elements_config belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the elements_config.</summary>
    public string Id { get; init; } = "";

    /// <summary>The value of <c>is_active</c>.</summary>
    public bool IsActive { get; init; }

    /// <summary>
    /// A URL-friendly name of the elements_config (i.e: slug). You will be able to query later
    /// using this key instead of the id (UUID) of the elements_config.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>The name of the elements_config.</summary>
    public string Name { get; init; } = "";

    /// <summary>Unique id of the organization that the elements_config belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the elements_config belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>Obj with levels as keys and the roles of each level as values.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<PermissionLevelRoleRead>> RolesToLevels
    {
        get;
        init;
    } = ReadOnlyDictionary<string, IReadOnlyList<PermissionLevelRoleRead>>.Empty;

    /// <summary>Obj with the options of the elements interface, e.g: primary color.</summary>
    public IReadOnlyDictionary<string, JsonElement> Settings { get; init; } =
        ReadOnlyDictionary<string, JsonElement>.Empty;

    /// <summary>
    /// Date and time when the elements_config was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>The webhook.</summary>
    public WebhookRead? Webhook { get; init; }

    internal static ElementsConfigRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ElementsConfigRead");
        return new()
        {
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            ElementsType = fields.Required("elements_type", Api.ElementsType.ReadJson),
            EmailNotifications = fields.OptionalValue(
                "email_notifications",
                JsonInput.Boolean
            ) ?? false,
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            IsActive = fields.Required("is_active", JsonInput.Boolean),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            RolesToLevels = fields.Required(
                "roles_to_levels",
                JsonInput.Map(JsonInput.List(PermissionLevelRoleRead.ReadJson))
            ),
            Settings = fields.Required("settings", JsonInput.AnyObject),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
            Webhook = fields.Optional("webhook", WebhookRead.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ElementsConfigRead")
            .Add("CreatedAt", CreatedAt)
            .Add("ElementsType", ElementsType)
            .Add("EmailNotifications", EmailNotifications)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("IsActive", IsActive)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("RolesToLevels", RolesToLevels)
            .Redact("Settings", Settings)
            .Add("UpdatedAt", UpdatedAt)
            .Add("Webhook", Webhook)
            .ToString();
}
