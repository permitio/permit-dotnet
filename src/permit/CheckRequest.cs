using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// One check of a <see cref="Permit.BulkCheckAsync"/>: whether a user may do an action on a
/// resource.
/// </summary>
public sealed record CheckRequest
{
    /// <summary>Creates a check.</summary>
    /// <param name="user">The user, or the key of the user.</param>
    /// <param name="action">The key of the action, such as <c>read</c>.</param>
    /// <param name="resource">The object or the resource type, also as a text.</param>
    /// <exception cref="ArgumentException">The action is blank.</exception>
    public CheckRequest(User user, string action, Resource resource)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentNullException.ThrowIfNull(resource);
        (User, Action, Resource) = (user, action, resource);
    }

    /// <summary>The user.</summary>
    public User User { get; }

    /// <summary>The key of the action.</summary>
    public string Action { get; }

    /// <summary>The object or the resource type.</summary>
    public Resource Resource { get; internal init; }

    /// <summary>
    /// Values for custom policy code in this check. A rule that you make in Permit cannot read
    /// them. They are merged with the context of the call and with
    /// <see cref="PermitClientOptions.Context"/>, and win over both.
    /// </summary>
    public IReadOnlyDictionary<string, object?>? Context { get; init; }

    internal static void WriteJson(JsonOutput json, CheckRequest value)
    {
        var fields = json.Object("CheckRequest");
        fields.Required("user", value.User, User.WriteJson);
        fields.Required("action", value.Action, JsonOutput.Text);
        fields.Required("resource", value.Resource, Resource.WriteJson);
        fields.Optional("context", Values.UnlessEmpty(value.Context), JsonOutput.AnyObject);
        fields.End();
    }

    /// <summary>
    /// Returns the check for a log. Personal data, attributes and contexts show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("CheckRequest")
            .Add("User", User)
            .Add("Action", Action)
            .Add("Resource", Resource)
            .Redact("Context", Context)
            .ToString();
}
