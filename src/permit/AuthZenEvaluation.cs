using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// A question in the words of AuthZEN: whether a subject may do an action on a resource.
/// </summary>
public sealed record AuthZenEvaluation
{
    /// <summary>Creates a question.</summary>
    /// <param name="subject">Who acts.</param>
    /// <param name="action">The key of the action, such as <c>read</c>.</param>
    /// <param name="resource">The object or the resource type.</param>
    /// <exception cref="ArgumentException">The action is blank.</exception>
    public AuthZenEvaluation(AuthZenSubject subject, string action, AuthZenResource resource)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentNullException.ThrowIfNull(resource);
        (Subject, Action, Resource) = (subject, action, resource);
    }

    /// <summary>Who acts.</summary>
    public AuthZenSubject Subject { get; }

    /// <summary>The key of the action.</summary>
    public string Action { get; }

    /// <summary>The object or the resource type.</summary>
    public AuthZenResource Resource { get; }

    /// <summary>
    /// Values for custom policy code. A rule that you make in Permit cannot read them. They are
    /// merged with <see cref="PermitClientOptions.Context"/>, and win over it.
    /// </summary>
    public IReadOnlyDictionary<string, object?>? Context { get; init; }

    internal static void WriteJson(JsonOutput json, AuthZenEvaluation value)
    {
        var fields = json.Object("AuthZenEvaluation");
        fields.Required("subject", value.Subject, AuthZenSubject.WriteJson);
        fields.Required("action", value.Action, WriteAction);
        fields.Required("resource", value.Resource, AuthZenResource.WriteJson);
        fields.Optional("context", Values.UnlessEmpty(value.Context), JsonOutput.AnyObject);
        fields.End();
    }

    internal static void WriteAction(JsonOutput json, string action)
    {
        var fields = json.Object("AuthZenAction");
        fields.Required("name", action, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the question for a log. Properties and the context show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AuthZenEvaluation")
            .Add("Subject", Subject)
            .Add("Action", Action)
            .Add("Resource", Resource)
            .Redact("Context", Context)
            .ToString();
}
