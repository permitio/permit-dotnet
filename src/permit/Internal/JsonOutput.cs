using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;

namespace PermitSDK.Internal;

/// <summary>
/// Writes one value of a request, and knows the model and the field that hold it.
/// </summary>
internal readonly struct JsonOutput(
    Utf8JsonWriter writer,
    string model,
    string field,
    bool isStored = false
)
{
    // The API answers with what it got, a few levels deeper, and the SDK reads 256 levels.
    public const int MaxDepth = 200;
    private const string HalfOfAPair = "has half of a surrogate pair";
    private const string SameNameTwice = "has an object with the same name twice";

    private Utf8JsonWriter Writer { get; } = writer;

    private string Model { get; } = model;

    private string Field { get; } = field;

    private bool IsStored { get; } = isStored;

    public static void Text(JsonOutput json, string value) =>
        json.Writer.WriteStringValue(json.Checked(value));

    public static void Integer(JsonOutput json, long value) => json.Writer.WriteNumberValue(value);

    public static void Boolean(JsonOutput json, bool value) => json.Writer.WriteBooleanValue(value);

    /// <summary>Writes any value that JSON has.</summary>
    public static void Any(JsonOutput json, object? value) => json.WriteAny(value, depth: 1);

    /// <summary>Writes an object with any content that JSON has.</summary>
    public static void AnyObject(JsonOutput json, IReadOnlyDictionary<string, object?> value) =>
        json.WriteMembers(value, depth: 1);

    /// <summary>
    /// Writes the same for something that the API stores, with limits for numbers.
    /// </summary>
    public static void StoredObject(JsonOutput json, IReadOnlyDictionary<string, object?> value) =>
        AnyObject(new JsonOutput(json.Writer, json.Model, json.Field, isStored: true), value);

    public static JsonWrite<IReadOnlyList<T>> List<T>(JsonWrite<T> write) =>
        (json, items) =>
        {
            json.Writer.WriteStartArray();
            foreach (var item in items)
            {
                write(json, item ?? throw json.Problem("holds null"));
            }
            json.Writer.WriteEndArray();
        };

    public static JsonWrite<IReadOnlyDictionary<string, T>> Map<T>(JsonWrite<T> write) =>
        (json, members) =>
        {
            json.Writer.WriteStartObject();
            foreach (var (name, value) in members)
            {
                json.Writer.WritePropertyName(json.Checked(name));
                write(json, value ?? throw json.Problem("holds null"));
            }
            json.Writer.WriteEndObject();
        };

    /// <summary>Starts an object with the fields of a model.</summary>
    public JsonObjectOutput Object(string name)
    {
        Writer.WriteStartObject();
        return new JsonObjectOutput(Writer, name);
    }

    private void WriteAny(object? value, int depth)
    {
        switch (value)
        {
            case null:
                Writer.WriteNullValue();
                break;
            case string text:
                Text(this, text);
                break;
            case bool boolean:
                Writer.WriteBooleanValue(boolean);
                break;
            case sbyte or byte or short or ushort or int or uint or long:
                Writer.WriteNumberValue(Convert.ToInt64(value, CultureInfo.InvariantCulture));
                break;
            case ulong number:
                Writer.WriteNumberValue(number);
                break;
            case decimal number:
                // A cast rounds twice, and can end on the other side of a limit.
                CheckSize(
                    double.Parse(
                        number.ToString(CultureInfo.InvariantCulture),
                        CultureInfo.InvariantCulture
                    ),
                    number.Scale == 0 && number is >= long.MinValue and <= ulong.MaxValue
                );
                Writer.WriteNumberValue(number);
                break;
            case double number when double.IsFinite(number):
                CheckSize(number);
                Writer.WriteNumberValue(number);
                break;
            case float number when float.IsFinite(number):
                CheckSize(number);
                Writer.WriteNumberValue(number);
                break;
            case double or float:
                throw Problem("holds a number that is not finite");
            case Guid id:
                Writer.WriteStringValue(id);
                break;
            case DateTimeOffset time:
                Writer.WriteStringValue(time);
                break;
            case DateTime:
                throw Problem(
                    "holds a DateTime, which can be in any time zone. Use DateTimeOffset"
                );
            case JsonElement element:
                WriteElement(element, depth);
                break;
            case JsonNode node:
                WriteNode(node, depth);
                break;
            case IReadOnlyDictionary<string, object?> members:
                WriteMembers(members, depth);
                break;
            case IDictionary<string, object?> members:
                WriteMembers(members, depth);
                break;
            case IDictionary members:
                WriteMembers(MembersOf(members), depth);
                break;
            case IEnumerable when value.GetType() is { Namespace: "Newtonsoft.Json.Linq" } type:
                throw Problem(
                    $"holds a {type.Name} of Newtonsoft.Json. "
                        + "Convert it with JsonNode.Parse(value.ToString(Formatting.None))"
                );
            // As a list, each of these would lose data: values, text or rows.
            case NameObjectCollectionBase or XmlNode or Array { Rank: > 1 }:
                throw NotInJson(value);
            case IEnumerable items when HasKeys(items):
                throw Problem(
                    $"holds a {value.GetType().Name}, which would lose its keys. "
                        + "Use a Dictionary<string, object?>"
                );
            case IEnumerable items and not byte[]:
                WriteItems(items.Cast<object?>(), depth);
                break;
            default:
                throw NotInJson(value);
        }
    }

    /// <summary>
    /// Refuses a number outside the limits of a write. An integer of 64 bits can have each value,
    /// and every other number is between the limits of those.
    /// </summary>
    private void CheckSize(double value, bool isInteger = false)
    {
        if (IsStored && !isInteger && value is <= long.MinValue or >= ulong.MaxValue)
        {
            throw Problem("holds a number outside -2^63 to 2^64. Send it as a text");
        }
    }

    /// <summary>
    /// Whether a collection is one of groups or of pairs, as each map is. A group itself is a list
    /// of its values.
    /// </summary>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2075",
        Justification = "The trimmer keeps each interface that this names, on every type that "
            + "has it."
    )]
    private static bool HasKeys(IEnumerable items) =>
        // No interface of this map says what its items are.
        items is StringDictionary
        || items
            .GetType()
            .GetInterfaces()
            .Where(type => type.IsGenericType)
            .Any(type =>
                type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
                && IsKeyed(type.GenericTypeArguments[0])
            );

    private static bool IsKeyed(Type type) =>
        type.IsGenericType
        && (
            type.GetGenericTypeDefinition() == typeof(IGrouping<,>)
            || type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>)
        );

    private void WriteElement(JsonElement element, int depth)
    {
        switch (Read(element, static json => json.ValueKind))
        {
            case JsonValueKind.Object:
                WriteMembers(Read(element, MembersOf), depth);
                break;
            case JsonValueKind.Array:
                WriteItems(element.EnumerateArray().Select(item => (object?)item), depth);
                break;
            case JsonValueKind.String:
                Text(this, Read(element, static json => json.GetString()!));
                break;
            case JsonValueKind.Number:
                CheckSize(
                    element.GetDouble(),
                    element.TryGetInt64(out _) || element.TryGetUInt64(out _)
                );
                element.WriteTo(Writer);
                break;
            case JsonValueKind.Undefined:
                throw Problem("holds a JsonElement without a value");
            default:
                element.WriteTo(Writer);
                break;
        }
    }

    private void WriteNode(JsonNode node, int depth)
    {
        switch (node)
        {
            case JsonObject members:
                Read(members, CountOf);
                WriteMembers(
                    members.Select(member =>
                        KeyValuePair.Create(member.Key, (object?)member.Value)
                    ),
                    depth
                );
                break;
            case JsonArray items:
                // The first use of a parsed node reads its JSON.
                Read(items, static json => json.Count);
                WriteItems(items, depth);
                break;
            case JsonValue value when value.TryGetValue<JsonElement>(out var element):
                WriteElement(element, depth);
                break;
            default:
                // It holds a value of .NET, for which the rules are the same as outside of a node.
                WriteAny(node.GetValue<object>(), depth);
                break;
        }
    }

    private void WriteMembers(IEnumerable<KeyValuePair<string, object?>> members, int depth)
    {
        CheckDepth(depth);
        // In the conditions of a condition set, an object has each name once.
        HashSet<string>? names = Field == "conditions" ? [] : null;
        Writer.WriteStartObject();
        foreach (var (name, value) in members)
        {
            if (names?.Add(name) == false)
            {
                throw Problem(SameNameTwice);
            }
            Writer.WritePropertyName(Checked(name));
            WriteAny(value, depth + 1);
        }
        Writer.WriteEndObject();
    }

    private void WriteItems(IEnumerable<object?> items, int depth)
    {
        CheckDepth(depth);
        Writer.WriteStartArray();
        foreach (var item in items)
        {
            WriteAny(item, depth + 1);
        }
        Writer.WriteEndArray();
    }

    private void CheckDepth(int depth)
    {
        if (depth > MaxDepth)
        {
            throw Problem($"holds itself, or is nested deeper than {MaxDepth} levels");
        }
    }

    /// <summary>
    /// Reads JSON that the caller has parsed. Nothing of the caller runs in here, so an exception
    /// is about that JSON.
    /// </summary>
    private TResult Read<T, TResult>(T json, Func<T, TResult> read)
    {
        try
        {
            return read(json);
        }
        catch (ObjectDisposedException)
        {
            throw Problem("holds JSON of a JsonDocument that is disposed. Use JsonElement.Clone()");
        }
        catch (InvalidOperationException)
        {
            throw Problem(PermitJson.NotUnicode);
        }
    }

    // The first use of a parsed node reads its JSON. The exception of .NET quotes the name.
    private int CountOf(JsonObject members)
    {
        try
        {
            return members.Count;
        }
        catch (ArgumentException)
        {
            throw Problem(SameNameTwice);
        }
    }

    private static IEnumerable<KeyValuePair<string, object?>> MembersOf(JsonElement json) =>
        [
            .. json.EnumerateObject()
                .Select(member => KeyValuePair.Create(member.Name, (object?)member.Value)),
        ];

    private IEnumerable<KeyValuePair<string, object?>> MembersOf(IDictionary members)
    {
        foreach (DictionaryEntry member in members)
        {
            yield return member.Key is string name
                ? KeyValuePair.Create(name, member.Value)
                : throw Problem($"holds a {member.Key.GetType().Name} as a key, and not a text");
        }
    }

    /// <summary>
    /// Returns a text that UTF-8 can hold. .NET would send U+FFFD for half of a surrogate pair, so
    /// different texts would become the same one.
    /// </summary>
    private string Checked(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsSurrogatePair(text, i))
            {
                i++;
            }
            else if (char.IsSurrogate(text[i]))
            {
                throw Problem(HalfOfAPair);
            }
        }
        return text;
    }

    private ArgumentException NotInJson(object value) =>
        Problem($"holds a {value.GetType().Name}, which JSON does not have");

    private ArgumentException Problem(string problem)
    {
        // The body itself has no field.
        var separator = Field.Length == 0 ? "" : ".";
        return new ArgumentException($"{Model}{separator}{Field} {problem}.");
    }
}
