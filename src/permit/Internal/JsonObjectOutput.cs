using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>Writes the fields of a model.</summary>
internal readonly struct JsonObjectOutput(Utf8JsonWriter writer, string model)
{
    /// <summary>Writes a field that must have a value.</summary>
    public void Required<T>(string name, T value, JsonWrite<T> write)
    {
        if (value is null)
        {
            throw new ArgumentException($"{model}.{name} is null, and must have a value.");
        }
        writer.WritePropertyName(name);
        write(new JsonOutput(writer, model, name), value);
    }

    /// <summary>Writes a field that must be there and can be null.</summary>
    public void RequiredOrNull<T>(string name, T? value, JsonWrite<T> write)
        where T : class => WriteOrNull(name, value, value is null, write);

    /// <inheritdoc cref="RequiredOrNull{T}(string, T, JsonWrite{T})"/>
    public void RequiredOrNull<T>(string name, T? value, JsonWrite<T> write)
        where T : struct => WriteOrNull(name, value, value is null, write);

    /// <summary>Writes a field, or nothing when it is null.</summary>
    public void Optional<T>(string name, T? value, JsonWrite<T> write)
        where T : class => WriteOrNull(name, value, clear: false, write);

    /// <inheritdoc cref="Optional{T}(string, T, JsonWrite{T})"/>
    public void Optional<T>(string name, T? value, JsonWrite<T> write)
        where T : struct => WriteOrNull(name, value, clear: false, write);

    /// <summary>
    /// Writes a field, or null when the caller clears it, or nothing when it is null.
    /// </summary>
    public void Optional<T>(string name, T? value, bool clear, JsonWrite<T> write)
        where T : class => WriteOrNull(name, value, clear, write);

    /// <inheritdoc cref="Optional{T}(string, T, bool, JsonWrite{T})"/>
    public void Optional<T>(string name, T? value, bool clear, JsonWrite<T> write)
        where T : struct => WriteOrNull(name, value, clear, write);

    /// <summary>Ends the object.</summary>
    public void End() => writer.WriteEndObject();

    private void WriteOrNull<T>(string name, T? value, bool clear, JsonWrite<T> write)
        where T : class
    {
        CheckClear(name, value is not null, clear);
        if (value is not null)
        {
            Required(name, value, write);
        }
        else if (clear)
        {
            writer.WriteNull(name);
        }
    }

    private void WriteOrNull<T>(string name, T? value, bool clear, JsonWrite<T> write)
        where T : struct
    {
        CheckClear(name, value is not null, clear);
        if (value is { } known)
        {
            Required(name, known, write);
        }
        else if (clear)
        {
            writer.WriteNull(name);
        }
    }

    private void CheckClear(string name, bool hasValue, bool clear)
    {
        if (hasValue && clear)
        {
            throw new ArgumentException(
                $"{model}.{name} has a value, so the request cannot also clear it."
            );
        }
    }
}
