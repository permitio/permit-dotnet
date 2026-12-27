using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>Strict JSON reading, and one fixed way to write it.</summary>
internal static class JsonText
{
    private static readonly JsonDocumentOptions Strict = new() { AllowDuplicateProperties = false };

    private static readonly JsonWriterOptions Pretty = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Indented = true,
        IndentSize = 2,
        NewLine = "\n",
    };

    public static JsonObject Read(string file)
    {
        try
        {
            return Parse(File.ReadAllText(file));
        }
        catch (Exception e) when (e is JsonException or InvalidDataException)
        {
            throw new InvalidDataException($"{file} is not a JSON object: {e.Message}", e);
        }
    }

    public static JsonObject Parse(string text) =>
        JsonNode.Parse(text, documentOptions: Strict) as JsonObject
        ?? throw new InvalidDataException("The document is not a JSON object.");

    /// <summary>Indents by two spaces, keeps numbers as written and ends with a newline.</summary>
    public static string Write(JsonNode json)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, Pretty))
        {
            json.WriteTo(writer);
        }
        return Encoding.UTF8.GetString(buffer.ToArray()) + "\n";
    }

    /// <summary>Returns a member as text, or null when it is missing or null.</summary>
    public static string? Member(JsonObject json, string name) =>
        json[name] switch
        {
            null => null,
            JsonValue value when value.GetValueKind() == JsonValueKind.String =>
                value.GetValue<string>(),
            var other => other.ToJsonString(),
        };

    public static IEnumerable<JsonObject> Objects(JsonObject json, string name) =>
        json[name] is JsonArray items
            ? items.Select(item =>
                item as JsonObject
                ?? throw new InvalidDataException($"{name} has an item that is not an object.")
            )
            : throw new InvalidDataException($"{name} is not a list.");

    public static bool HasExactly(JsonObject json, params ReadOnlySpan<string> keys)
    {
        if (json.Count != keys.Length)
        {
            return false;
        }
        foreach (var key in keys)
        {
            if (!json.ContainsKey(key))
            {
                return false;
            }
        }
        return true;
    }

    public static string Sha256(string text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
