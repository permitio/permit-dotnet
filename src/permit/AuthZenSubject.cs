using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Who acts, in the words of AuthZEN. For Permit it is a user, and the ID is the key of the user.
/// </summary>
public sealed record AuthZenSubject
{
    /// <summary>Creates a subject.</summary>
    /// <param name="type">The type, such as <c>user</c>.</param>
    /// <param name="id">The key of the user in Permit.</param>
    /// <exception cref="ArgumentException">The type or the ID is blank.</exception>
    public AuthZenSubject(string type, string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        (Type, Id) = (type, id);
    }

    /// <summary>The type, such as <c>user</c>.</summary>
    public string Type { get; }

    /// <summary>The key of the user in Permit.</summary>
    public string Id { get; }

    /// <summary>
    /// The properties, which are empty unless they are set. The PDP reads them as attributes of the
    /// user, but not <c>first_name</c>, <c>last_name</c> and <c>email</c>: these three are for
    /// custom policy code, and a rule that you make in Permit does not read them. Permit uses the
    /// names <c>roles</c> and <c>tenants</c> itself. Do not use them for attributes of a user, and
    /// pass on only those claims of a login that your rules need.
    /// </summary>
    /// <remarks>
    /// The PDP container adds stored attributes as for <see cref="User.Attributes"/>. A subject
    /// that a search found has values of the type <see cref="System.Text.Json.JsonElement"/>, or
    /// null.
    /// </remarks>
    public IReadOnlyDictionary<string, object?> Properties
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value, nameof(Properties));
            field = Values.CopyNames(value);
        }
    } = Values.None;

    internal static void WriteJson(JsonOutput json, AuthZenSubject value)
    {
        var fields = json.Object("AuthZenSubject");
        fields.Required("type", value.Type, JsonOutput.Text);
        fields.Required("id", value.Id, JsonOutput.Text);
        fields.Optional("properties", Values.UnlessEmpty(value.Properties), JsonOutput.AnyObject);
        fields.End();
    }

    internal static AuthZenSubject ReadJson(JsonInput json)
    {
        var fields = json.Object("AuthZenSubject");
        return new(fields.Required("type", JsonInput.Key), fields.Required("id", JsonInput.Key))
        {
            Properties = fields.Optional("properties", JsonInput.Values) ?? Values.None,
        };
    }

    /// <summary>
    /// Returns the type and the ID for a log. The properties show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AuthZenSubject")
            .Add("Type", Type)
            .Add("Id", Id)
            .Redact("Properties", Values.UnlessEmpty(Properties))
            .ToString();
}
