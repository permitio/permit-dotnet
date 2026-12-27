using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The user that a question to the PDP is about. A text converts to a user with that key.
/// </summary>
/// <remarks>
/// The PDP already has the roles and the attributes of the user that Permit stores. What is set
/// here counts for this question only.
/// </remarks>
public sealed record User
{
    /// <summary>Creates a user.</summary>
    /// <param name="key">The key of the user in Permit.</param>
    /// <exception cref="ArgumentException">The key is blank.</exception>
    public User(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        Key = key;
    }

    /// <summary>The key of the user in Permit.</summary>
    public string Key { get; }

    /// <summary>
    /// The email address, for custom policy code. A rule that you make in Permit does not read it.
    /// A rule on <c>user.email</c> reads the address that Permit stores, or the one that you put
    /// into <see cref="Attributes"/> as <c>email</c>.
    /// </summary>
    public string? Email { get; init; }

    /// <summary>
    /// The first name, for custom policy code. A rule that you make in Permit does not read it.
    /// </summary>
    public string? FirstName { get; init; }

    /// <summary>
    /// The last name, for custom policy code. A rule that you make in Permit does not read it.
    /// </summary>
    public string? LastName { get; init; }

    /// <summary>
    /// Attributes for attribute-based rules. Permit uses the names <c>roles</c> and <c>tenants</c>
    /// itself. Do not use them for attributes of a user, and pass on only those claims of a login
    /// that your rules need.
    /// </summary>
    /// <remarks>
    /// Send a long ID as text, because a long number can lose digits. The PDP container adds the
    /// stored attributes that you leave out. If an attribute is an object in both places, it adds
    /// the stored fields that you leave out, and a null that you send stays null.
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>Converts a key to a user.</summary>
    /// <param name="key">The key of the user.</param>
    /// <returns>The user.</returns>
    /// <exception cref="ArgumentException">The key is blank.</exception>
    public static implicit operator User(string key) => FromString(key);

    /// <summary>Returns the user with a key. A text converts to a user in the same way.</summary>
    /// <param name="key">The key of the user.</param>
    /// <returns>The user.</returns>
    /// <exception cref="ArgumentException">The key is blank.</exception>
    public static User FromString(string key) => new(key);

    internal static void WriteJson(JsonOutput json, User value)
    {
        var fields = json.Object("User");
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Optional("email", value.Email, JsonOutput.Text);
        fields.Optional("first_name", value.FirstName, JsonOutput.Text);
        fields.Optional("last_name", value.LastName, JsonOutput.Text);
        fields.Optional("attributes", Values.UnlessEmpty(value.Attributes), JsonOutput.AnyObject);
        fields.End();
    }

    /// <summary>
    /// Returns the key for a log. The names, the email address and the attributes show as
    /// [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("User")
            .Add("Key", Key)
            .Redact("Email", Email)
            .Redact("FirstName", FirstName)
            .Redact("LastName", LastName)
            .Redact("Attributes", Attributes)
            .ToString();
}
