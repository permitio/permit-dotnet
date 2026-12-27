using System.Buffers;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>Reads a value of a reply.</summary>
internal delegate T JsonRead<out T>(JsonInput json);

/// <summary>Writes a value of a request.</summary>
internal delegate void JsonWrite<in T>(JsonOutput json, T value);

/// <summary>Reads the body of a reply, and writes that of a request.</summary>
internal static class PermitJson
{
    /// <summary>What is wrong with JSON whose text .NET cannot decode.</summary>
    public const string NotUnicode =
        "has text that is not valid Unicode, such as half of a surrogate pair";

    private const string Body = "the body";

    private static readonly JsonDocumentOptions Strict = new()
    {
        AllowDuplicateProperties = false,
        MaxDepth = 256,
    };

    private static readonly JsonDocumentOptions WithDuplicates = new() { MaxDepth = 256 };

    // The body is never a part of an HTML page, so other text than ASCII can stay as it is.
    private static readonly JsonWriterOptions Readable = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Reads a body.</summary>
    /// <exception cref="JsonException">
    /// The body is not what the API documents. The message names the field and never quotes the
    /// body, which can hold a credential.
    /// </exception>
    public static T Read<T>(ReadOnlySpan<byte> body, JsonRead<T> read) =>
        read(new JsonInput(Parse(body), Body, ""));

    /// <summary>Returns a value as a body.</summary>
    /// <exception cref="ArgumentException">
    /// The value cannot be sent. The message names the field and never quotes the value.
    /// </exception>
    public static byte[] Write<T>(T value, JsonWrite<T> write)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, Readable))
        {
            write(new JsonOutput(writer, Body, ""), value);
        }
        return buffer.WrittenSpan.ToArray();
    }

    private static JsonElement Parse(ReadOnlySpan<byte> body)
    {
        // The exceptions of the parser can quote the body, so they are not inner exceptions.
        try
        {
            return JsonElement.Parse(body, Strict);
        }
        catch (JsonException)
        {
            throw new JsonException(
                IsJson(body)
                    ? $"{Body} has an object with the same name twice"
                    : $"{Body} is not valid JSON"
            );
        }
        catch (InvalidOperationException)
        {
            throw new JsonException($"{Body} {NotUnicode}");
        }
    }

    private static bool IsJson(ReadOnlySpan<byte> body)
    {
        try
        {
            JsonElement.Parse(body, WithDuplicates);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
