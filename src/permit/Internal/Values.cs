using System.Collections.ObjectModel;
using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>Attributes and contexts: objects with any content that JSON has.</summary>
internal static class Values
{
    public static readonly IReadOnlyDictionary<string, object?> None = ReadOnlyDictionary<
        string,
        object?
    >.Empty;

    public static readonly IReadOnlyDictionary<string, JsonElement> NoElements = ReadOnlyDictionary<
        string,
        JsonElement
    >.Empty;

    // An object that a request can hold is less deep than this.
    private static readonly JsonDocumentOptions Deep = new() { MaxDepth = 256 };

    /// <summary>Returns null for an empty object, so that a request leaves it out.</summary>
    public static IReadOnlyDictionary<string, object?>? UnlessEmpty(
        IReadOnlyDictionary<string, object?>? values
    ) => values is null or { Count: 0 } ? null : values;

    /// <summary>
    /// Copies the names and the values of an object, but not what is in a value. Without any it
    /// returns <see cref="None"/>, so that two records without properties are equal.
    /// </summary>
    public static IReadOnlyDictionary<string, object?> CopyNames(
        IReadOnlyDictionary<string, object?> values
    ) => values.Count == 0 ? None : new Dictionary<string, object?>(values).AsReadOnly();

    /// <summary>
    /// Copies an object with all that is in it, so that a later change has no effect. Its values
    /// are then of the type <see cref="JsonElement"/>.
    /// </summary>
    /// <param name="values">The object, or null for an empty one.</param>
    /// <param name="model">What holds the object, for an exception.</param>
    /// <param name="field">The name of the object, for an exception.</param>
    /// <exception cref="ArgumentException">JSON does not have one of the values.</exception>
    public static IReadOnlyDictionary<string, object?> Copy(
        IReadOnlyDictionary<string, object?>? values,
        string model,
        string field
    )
    {
        if (UnlessEmpty(values) is not { } known)
        {
            return None;
        }
        var json = PermitJson.Write(known, (output, value) =>
        {
            var fields = output.Object(model);
            fields.Required(field, value, JsonOutput.AnyObject);
            fields.End();
        });
        return MembersOf(JsonElement.Parse(json, Deep).GetProperty(field))!;
    }

    /// <summary>
    /// Merges two objects. The second one wins, but if both have an object under one name, these
    /// are merged too.
    /// </summary>
    /// <param name="first">A result of <see cref="Copy"/> or of this method.</param>
    /// <param name="second">A result of <see cref="Copy"/> or of this method.</param>
    public static IReadOnlyDictionary<string, object?> Merge(
        IReadOnlyDictionary<string, object?> first,
        IReadOnlyDictionary<string, object?> second
    )
    {
        var merged = new Dictionary<string, object?>(first);
        foreach (var (name, value) in second)
        {
            var before = MembersOf(merged.GetValueOrDefault(name));
            var after = MembersOf(value);
            merged[name] = before is null || after is null ? value : Merge(before, after);
        }
        return merged;
    }

    private static IReadOnlyDictionary<string, object?>? MembersOf(object? value)
    {
        if (value is not JsonElement { ValueKind: JsonValueKind.Object } json)
        {
            return value as IReadOnlyDictionary<string, object?>;
        }
        var members = new Dictionary<string, object?>();
        foreach (var member in json.EnumerateObject())
        {
            members[member.Name] = member.Value;
        }
        return members;
    }
}
