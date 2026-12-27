using System.Text;

namespace PermitSDK.Internal;

/// <summary>Percent-encodes text for a path segment or a query.</summary>
internal static class PercentEncoder
{
    private static readonly UTF8Encoding Strict = new(false, throwOnInvalidBytes: true);

    /// <summary>
    /// Returns the encoded text, or null if the text has half of a surrogate pair. .NET would send
    /// U+FFFD for each half, so different keys would become the same key.
    /// </summary>
    public static string? Encode(string text)
    {
        try
        {
            _ = Strict.GetByteCount(text);
        }
        catch (EncoderFallbackException)
        {
            return null;
        }
#pragma warning disable RS0030 // The one place that encodes.
        return Uri.EscapeDataString(text);
#pragma warning restore RS0030
    }
}
