using System.Text;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// The credential that the Permit proxy adds to the requests it sends on. Its text shows as
/// <c>[REDACTED]</c>, so that no log has it.
/// </summary>
/// <remarks>
/// <para>It gives the proxy config its <see cref="AuthMechanism"/>, so there is no need to set
/// that.</para>
/// <para>A text that was read from a proxy config does not say if it is a token or a user name and
/// a password. To create or change another proxy config with it, also set the auth mechanism that
/// was read.</para>
/// </remarks>
public sealed class ProxyConfigSecret : IEquatable<ProxyConfigSecret>
{
    /// <summary>
    /// The API gives this in place of a credential, and keeps the stored one if it gets this.
    /// </summary>
    private const string Mask = "********";

    private static readonly UTF8Encoding Strict = new(false, throwOnInvalidBytes: true);

    private readonly string? text;
    private readonly IReadOnlyDictionary<string, string>? headers;

    // Null if the text can be of either kind. Two equal credentials can differ in it.
    private readonly AuthMechanism? mechanism;

    private ProxyConfigSecret(string text, AuthMechanism? mechanism)
    {
        this.text = text;
        this.mechanism = text == Mask ? null : mechanism;
    }

    private ProxyConfigSecret(IReadOnlyDictionary<string, string> headers)
    {
        this.headers = headers;
        mechanism = AuthMechanism.Headers;
    }

    /// <summary>
    /// Whether this is a text that can be a token, or a user name and a password.
    /// </summary>
    internal bool CanBeBasic =>
        mechanism is null && text?.Contains(':', StringComparison.Ordinal) == true;

    /// <summary>Returns a bearer token.</summary>
    /// <param name="token">The token.</param>
    /// <returns>The credential.</returns>
    public static ProxyConfigSecret Bearer(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return new ProxyConfigSecret(token, AuthMechanism.Bearer);
    }

    /// <summary>Returns a user name and a password.</summary>
    /// <param name="username">The user name, which cannot have a colon.</param>
    /// <param name="password">The password.</param>
    /// <returns>The credential.</returns>
    public static ProxyConfigSecret Basic(string username, string password)
    {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(password);
        if (username.Contains(':', StringComparison.Ordinal))
        {
            throw new ArgumentException("The user name has a colon.", nameof(username));
        }
        return new ProxyConfigSecret($"{username}:{password}", AuthMechanism.Basic);
    }

    /// <summary>Returns headers that hold the credential.</summary>
    /// <param name="headers">The values of the headers by name.</param>
    /// <returns>The credential.</returns>
    public static ProxyConfigSecret Headers(IReadOnlyDictionary<string, string> headers)
    {
        ArgumentNullException.ThrowIfNull(headers);
        return new ProxyConfigSecret(new Dictionary<string, string>(headers).AsReadOnly());
    }

    /// <summary>
    /// Returns the token, or the user name and the password with a colon between them. Do not log
    /// it.
    /// </summary>
    /// <returns>The credential, or null if it is in headers.</returns>
    public string? RevealText() => text;

    /// <summary>Returns the headers. Do not log them.</summary>
    /// <returns>The headers, or null if the credential is a text.</returns>
    public IReadOnlyDictionary<string, string>? RevealHeaders() => headers;

    /// <summary>Returns whether both hold the same credential.</summary>
    /// <param name="other">The other one.</param>
    /// <returns>Whether they are equal.</returns>
    public bool Equals(ProxyConfigSecret? other) =>
        other is not null
        && text == other.text
        && headers?.Count == other.headers?.Count
        && (headers ?? new Dictionary<string, string>()).All(header =>
            other.headers!.TryGetValue(header.Key, out var value) && value == header.Value
        );

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as ProxyConfigSecret);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(text, headers?.Count);

    /// <summary>Returns a marker in place of the credential.</summary>
    /// <returns>The text <c>[REDACTED]</c>.</returns>
    public override string ToString() => Redactor.Marker;

    /// <summary>
    /// Returns each text that no exception may show. The password counts by itself too, or the user
    /// name if there is no password, and so does the form in which the proxy sends both.
    /// </summary>
    internal IEnumerable<string> Credentials()
    {
        if (text is null)
        {
            return headers!.Values.SelectMany(Call.PartsOfHeader);
        }
        if (text.Split(':', 2) is not [var user, var password])
        {
            return [text];
        }
        var sent = Convert.ToBase64String(Strict.GetBytes(text));
        return [text, password.Length > 0 ? password : user, sent];
    }

    /// <summary>
    /// Returns the auth mechanism to send with a secret: the one that is set, or else that of the
    /// secret.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The secret needs another one than what is set.
    /// </exception>
    internal static AuthMechanism? MechanismFor(ProxyConfigSecret? secret, AuthMechanism? set)
    {
        if (secret?.mechanism is not { } needed || set == needed)
        {
            return set;
        }
        // The secret can fit a mechanism that this version does not know.
        if (
            set == AuthMechanism.Bearer
            || set == AuthMechanism.Basic
            || set == AuthMechanism.Headers
        )
        {
            throw new ArgumentException(
                $"The secret needs the auth mechanism {needed}, and {set} is set. Leave out the "
                    + "auth mechanism, or give another secret."
            );
        }
        return set ?? needed;
    }

    internal static ProxyConfigSecret ReadJson(JsonInput json) =>
        json.IsText ? new(JsonInput.Text(json), null) : new(JsonInput.Map(JsonInput.Text)(json));

    internal static void WriteJson(JsonOutput json, ProxyConfigSecret secret)
    {
        if (secret.headers is { } headers)
        {
            JsonOutput.Map<string>(JsonOutput.Text)(json, headers);
        }
        else
        {
            JsonOutput.Text(json, secret.text!);
        }
    }
}
