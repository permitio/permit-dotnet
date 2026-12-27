using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ApiSpecs;

/// <summary>A C# type, and the code that reads and writes its values.</summary>
internal sealed partial record ModelType
{
    private const string Dictionary = "ReadOnlyDictionary<string, ";

    /// <summary>The type as C# writes it, such as <c>IReadOnlyList&lt;UserRole&gt;</c>.</summary>
    public required string Name { get; init; }

    /// <summary>Whether it is a value type, whose nullable form is another type.</summary>
    public bool IsValue { get; init; }

    /// <summary>An expression for the JsonRead that reads a value.</summary>
    public required string Reader { get; init; }

    /// <summary>The writer of an object with any content.</summary>
    public const string StoredObject = "JsonOutput.StoredObject";

    /// <summary>
    /// An expression for the JsonWrite that writes a value, or null when no request has one.
    /// </summary>
    public required string? Writer { get; init; }

    /// <summary>
    /// The value of a new object of a reply for tests, or null when that of the type is fine.
    /// </summary>
    public required string? Empty { get; init; }

    /// <summary>Returns a JSON value of the type, for the tests of the models.</summary>
    public required Func<JsonNode> Sample { get; init; }

    /// <summary>
    /// Whether a value can hold any content: any value, or texts in a map or in nested lists.
    /// </summary>
    public bool HasAnyContent =>
        Name.Contains("JsonElement", StringComparison.Ordinal)
        || Name.Contains("object?", StringComparison.Ordinal)
        || (NestedTexts().IsMatch(Name) && Name != "IReadOnlyList<string>");

    public static ModelType Integer { get; } = Basic("long", "Integer", "9007199254740993");

    public static ModelType Boolean { get; } = Basic("bool", "Boolean", "true");

    /// <summary>A date and time. No request of the SDK has one.</summary>
    public static ModelType Time { get; } =
        Basic("DateTimeOffset", "Time", "\"2026-12-22T18:33:40.123456Z\"") with
        {
            Writer = null,
        };

    /// <summary>Any value. No request of the SDK has one.</summary>
    public static ModelType Any { get; } =
        Basic("JsonElement", "Any", "{\"n\": 9007199254740993, \"none\": null}") with
        {
            Writer = null,
        };

    public static ModelType Text(string sample) =>
        new()
        {
            Name = "string",
            Reader = "JsonInput.Text",
            Writer = "JsonOutput.Text",
            Empty = "\"\"",
            Sample = () => JsonValue.Create(sample),
        };

    /// <summary>
    /// Returns an object with any content. A caller gives .NET values, and a reply has JSON.
    /// </summary>
    public static ModelType AnyObject(bool isRequest)
    {
        var value = isRequest ? "object?" : "JsonElement";
        return new()
        {
            Name = $"I{Dictionary}{value}>",
            Reader = isRequest ? "JsonInput.Values" : "JsonInput.AnyObject",
            Writer = StoredObject,
            Empty = $"{Dictionary}{value}>.Empty",
            Sample = Any.Sample,
        };
    }

    /// <summary>Returns a type of the SDK that reads and writes itself.</summary>
    public static ModelType Of(string name, Func<JsonNode> sample) =>
        new()
        {
            Name = name,
            Reader = $"{name}.ReadJson",
            Writer = $"{name}.WriteJson",
            Empty = "new(\"\")",
            Sample = sample,
        };

    public static ModelType Enumeration(string name, string sample) =>
        Of(name, () => JsonValue.Create(sample)) with
        {
            IsValue = true,
            Empty = null,
        };

    public ModelType List() =>
        new()
        {
            Name = $"IReadOnlyList<{Name}>",
            Reader = $"JsonInput.List({Reader})",
            Writer = Writer is null ? null : $"JsonOutput.List<{Name}>({Writer})",
            Empty = "[]",
            Sample = () => new JsonArray(Sample()),
        };

    public ModelType Map() =>
        new()
        {
            Name = $"I{Dictionary}{Name}>",
            Reader = $"JsonInput.Map({Reader})",
            Writer = Writer is null ? null : $"JsonOutput.Map<{Name}>({Writer})",
            Empty = $"{Dictionary}{Name}>.Empty",
            Sample = () => new JsonObject { ["a_key"] = Sample() },
        };

    private static ModelType Basic(string name, string method, string sample) =>
        new()
        {
            Name = name,
            IsValue = true,
            Reader = $"JsonInput.{method}",
            Writer = $"JsonOutput.{method}",
            Empty = null,
            Sample = () => JsonNode.Parse(sample)!,
        };

    [GeneratedRegex("^(IReadOnlyList<|IReadOnlyDictionary<string, )+string>+$")]
    private static partial Regex NestedTexts();
}
