using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A credential. Its text shows as <c>[REDACTED]</c>, so that no log has it.</summary>
/// <param name="value">The credential.</param>
public sealed class Secret(string value) : IEquatable<Secret>
{
    private readonly string value = value ?? throw new ArgumentNullException(nameof(value));

    /// <summary>Returns the credential. Do not log it.</summary>
    /// <returns>The credential.</returns>
    public string Reveal() => value;

    /// <summary>Returns whether both hold the same credential.</summary>
    /// <param name="other">The other one.</param>
    /// <returns>Whether they are equal.</returns>
    public bool Equals(Secret? other) => other is not null && value == other.value;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as Secret);

    /// <inheritdoc/>
    public override int GetHashCode() => value.GetHashCode(StringComparison.Ordinal);

    /// <summary>Returns a marker in place of the credential.</summary>
    /// <returns>The text <c>[REDACTED]</c>.</returns>
    public override string ToString() => Redactor.Marker;

    internal static Secret ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, Secret secret) =>
        JsonOutput.Text(json, secret.value);
}
