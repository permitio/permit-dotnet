namespace PermitSDK.Internal;

/// <summary>
/// An API key or a token that does not print. Only <see cref="Reveal"/> returns it.
/// </summary>
internal sealed class ApiKey
{
    private readonly string value;

    /// <summary>Wraps an API key.</summary>
    /// <param name="value">The key.</param>
    /// <param name="setting">Where the key came from, for the error.</param>
    /// <exception cref="ArgumentException">
    /// The key is blank, or a header cannot hold it. The message does not quote it.
    /// </exception>
    public ApiKey(string? value, string setting = "options.ApiKey")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, setting);
        if (value.AsSpan().ContainsAnyExceptInRange('!', '~'))
        {
            throw new ArgumentException(
                "The value holds a space, a line break or another character that is not valid.",
                setting
            );
        }
        this.value = value;
    }

    /// <summary>Returns the key, to send it or to search for it.</summary>
    public string Reveal() => value;

    /// <inheritdoc/>
    public override string ToString() => Redactor.Marker;
}
