// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ElementsConfigs.CreateAsync</c>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record ElementsConfigCreate
{
    /// <summary>The type of the elements interface, e.g: user management.</summary>
    public required ElementsType ElementsType { get; init; }

    /// <summary>
    /// Whether to send email notifications to users using your Email Provider you set.
    /// </summary>
    public bool? EmailNotifications { get; init; }

    /// <summary>
    /// A URL-friendly name of the elements_config (i.e: slug). You will be able to query later
    /// using this key instead of the id (UUID) of the elements_config.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>The name of the elements_config.</summary>
    public required string Name { get; init; }

    /// <summary>
    /// The keys are the levels <c>LEVEL_1</c>, <c>LEVEL_2</c>, <c>LEVEL_3</c>, <c>LEVEL_4</c>,
    /// <c>HIDDEN</c> and <c>UNCONFIGURED</c>. The values are the keys or IDs of the roles that have
    /// the level.
    /// </summary>
    /// <remarks>Obj with levels as keys and role ids as values.</remarks>
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> RolesToLevels
    {
        get;
        init;
    }

    /// <summary>Obj with the options of the elements interface, e.g: primary color.</summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public required IReadOnlyDictionary<string, object?> Settings { get; init; }

    /// <summary>
    /// What Permit calls when a logged-in user approves an access request, or approves or denies an
    /// operation approval. In a user management element, it is called when a user is added with a
    /// role, and when a role is assigned or removed. <c>permit.AccessRequests.ApproveAsync</c> does
    /// not call it.
    /// </summary>
    /// <remarks>
    /// With a webhook or with <c>EmailNotifications</c>, a user management element does not add a
    /// user with an email and a role at once. It creates a pending invite, and the user has the
    /// role only after the invite is approved, see <c>permit.UserInvites.ApproveAsync</c>.
    /// </remarks>
    public WebhookCreateWithElements? Webhook { get; init; }

    internal static void WriteJson(JsonOutput json, ElementsConfigCreate value)
    {
        var fields = json.Object("ElementsConfigCreate");
        fields.Required("elements_type", value.ElementsType, Api.ElementsType.WriteJson);
        fields.Optional("email_notifications", value.EmailNotifications, JsonOutput.Boolean);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("name", value.Name, JsonOutput.Text);
        fields.Required(
            "roles_to_levels",
            value.RolesToLevels,
            JsonOutput.Map<IReadOnlyList<string>>(JsonOutput.List<string>(JsonOutput.Text))
        );
        fields.Required("settings", value.Settings, JsonOutput.StoredObject);
        fields.Optional("webhook", value.Webhook, WebhookCreateWithElements.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ElementsConfigCreate")
            .Add("ElementsType", ElementsType)
            .Add("EmailNotifications", EmailNotifications)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("RolesToLevels", RolesToLevels)
            .Redact("Settings", Settings)
            .Add("Webhook", Webhook)
            .ToString();
}
