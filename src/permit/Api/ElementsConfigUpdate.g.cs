// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ElementsConfigs.UpdateAsync</c>.</summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record ElementsConfigUpdate
{
    /// <summary>
    /// The new type. Do not change the type of a configuration whose roles have levels. Create a
    /// new configuration instead.
    /// </summary>
    /// <remarks>The type of the elements interface, e.g: user management.</remarks>
    public ElementsType? ElementsType { get; init; }

    /// <summary>
    /// Whether to send email notifications to users using your Email Provider you set.
    /// </summary>
    public bool? EmailNotifications { get; init; }

    /// <summary>The name of the elements_config.</summary>
    public string? Name { get; init; }

    /// <summary>
    /// The keys are the levels <c>LEVEL_1</c>, <c>LEVEL_2</c>, <c>LEVEL_3</c>, <c>LEVEL_4</c>,
    /// <c>HIDDEN</c> and <c>UNCONFIGURED</c>. The values are the keys or IDs of the roles that have
    /// the level. A role that is left out keeps its level. To take it away, list the role under
    /// <c>HIDDEN</c>.
    /// </summary>
    /// <remarks>Obj with levels as keys and role ids as values.</remarks>
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> RolesToLevels
    {
        get;
        init;
    }

    /// <summary>
    /// The new settings, which replace all old ones. Those for operation approvals need a
    /// <c>resource</c>.
    /// </summary>
    /// <remarks>
    /// <para>Obj with the options of the elements interface, e.g: primary color.</para>
    /// <para>The client refuses a number of 2^64 or more. Send it as a text.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? Settings { get; init; }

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
    public WebhookUpdate? Webhook { get; init; }

    internal static void WriteJson(JsonOutput json, ElementsConfigUpdate value)
    {
        var fields = json.Object("ElementsConfigUpdate");
        fields.Optional("elements_type", value.ElementsType, Api.ElementsType.WriteJson);
        fields.Optional("email_notifications", value.EmailNotifications, JsonOutput.Boolean);
        fields.Optional("name", value.Name, JsonOutput.Text);
        fields.Required(
            "roles_to_levels",
            value.RolesToLevels,
            JsonOutput.Map<IReadOnlyList<string>>(JsonOutput.List<string>(JsonOutput.Text))
        );
        fields.Optional("settings", value.Settings, JsonOutput.StoredObject);
        fields.Optional("webhook", value.Webhook, WebhookUpdate.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ElementsConfigUpdate")
            .Add("ElementsType", ElementsType)
            .Add("EmailNotifications", EmailNotifications)
            .Add("Name", Name)
            .Add("RolesToLevels", RolesToLevels)
            .Redact("Settings", Settings)
            .Add("Webhook", Webhook)
            .ToString();
}
