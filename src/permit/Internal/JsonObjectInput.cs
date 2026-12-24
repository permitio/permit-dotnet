using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>Reads the fields of a model, and ignores those that it does not have.</summary>
internal readonly struct JsonObjectInput(JsonElement value, string model)
{
    /// <summary>Reads a field that must have a value.</summary>
    public T Required<T>(string name, JsonRead<T> read) =>
        Find(name, mustExist: true) is { } field ? read(field) : throw Problem(name, "is null");

    /// <summary>
    /// Reads a field, or returns null when it is null, or missing without <c>mustExist</c>.
    /// </summary>
    public T? Optional<T>(string name, JsonRead<T> read, bool mustExist = false)
        where T : class => Find(name, mustExist) is { } field ? read(field) : null;

    /// <summary>As <see cref="Optional"/>, for a value type.</summary>
    public T? OptionalValue<T>(string name, JsonRead<T> read, bool mustExist = false)
        where T : struct => Find(name, mustExist) is { } field ? read(field) : null;

    private JsonInput? Find(string name, bool mustExist)
    {
        if (!value.TryGetProperty(name, out var found))
        {
            return mustExist ? throw Problem(name, "is missing") : null;
        }
        return found.ValueKind == JsonValueKind.Null ? null : new JsonInput(found, model, name);
    }

    private JsonException Problem(string name, string problem) => new($"{model}.{name} {problem}");
}
