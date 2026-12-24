using System.Collections.ObjectModel;
using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>A value of a reply, with the model and the field that hold it.</summary>
internal readonly struct JsonInput(JsonElement value, string model, string field)
{
    public bool IsText => Value.ValueKind == JsonValueKind.String;

    public bool IsList => Value.ValueKind == JsonValueKind.Array;

    private JsonElement Value { get; } = value;

    private string Model { get; } = model;

    private string Field { get; } = field;

    public static string Text(JsonInput json)
    {
        try
        {
            return json.IsText ? json.Value.GetString()! : throw json.Problem("must be a text");
        }
        catch (InvalidOperationException)
        {
            throw json.Problem(PermitJson.NotUnicode);
        }
    }

    /// <summary>Reads a key that a later request can send, so it is not blank.</summary>
    public static string Key(JsonInput json)
    {
        var key = Text(json);
        return string.IsNullOrWhiteSpace(key) ? throw json.Problem("is blank") : key;
    }

    public static long Integer(JsonInput json) =>
        json.Value.ValueKind == JsonValueKind.Number && json.Value.TryGetInt64(out var number)
            ? number
            : throw json.Problem("must be an integer of up to 64 bits");

    public static bool Boolean(JsonInput json) =>
        json.Value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw json.Problem("must be true or false"),
        };

    /// <summary>
    /// Reads a date and time as UTC. The API leaves out the offset of some, which are in UTC too.
    /// </summary>
    public static DateTimeOffset Time(JsonInput json)
    {
        try
        {
            if (json.IsText && json.Value.TryGetDateTime(out var time))
            {
                if (time.Kind == DateTimeKind.Unspecified)
                {
                    return new DateTimeOffset(time, TimeSpan.Zero);
                }
                // For a text without an offset, this would use the time zone of the machine.
                if (json.Value.TryGetDateTimeOffset(out var withOffset))
                {
                    return withOffset.ToUniversalTime();
                }
            }
        }
        catch (InvalidOperationException)
        {
            throw json.Problem(PermitJson.NotUnicode);
        }
        throw json.Problem("must be a date and time");
    }

    public static JsonElement Any(JsonInput json) => json.Value;

    /// <summary>Reads an object with any content.</summary>
    public static IReadOnlyDictionary<string, JsonElement> AnyObject(JsonInput json) =>
        json.Members(member => member.Value);

    /// <summary>
    /// Reads an object with any content for a model that callers also send. Its values are of the
    /// type <see cref="JsonElement"/>, which a request can hold too, or null.
    /// </summary>
    public static IReadOnlyDictionary<string, object?> Values(JsonInput json) =>
        json.Members<object?>(member =>
            member.Value.ValueKind == JsonValueKind.Null ? null : member.Value
        );

    /// <summary>Reads a list of texts, for which the API can give one text.</summary>
    public static IReadOnlyList<string> TextOrList(JsonInput json) =>
        json.IsText ? [Text(json)] : List(Text)(json);

    public static JsonRead<IReadOnlyList<T>> List<T>(JsonRead<T> read) =>
        json =>
        {
            if (!json.IsList)
            {
                throw json.Problem("must be a list");
            }
            var field = json.Field + "[]";
            return
            [
                .. json
                    .Value.EnumerateArray()
                    .Select(item => read(new JsonInput(item, json.Model, field))),
            ];
        };

    /// <summary>
    /// Reads an object that has a list in a field, or there a page with the list, as the spec says.
    /// </summary>
    public static JsonRead<IReadOnlyList<T>> ListIn<T>(string name, JsonRead<T> read)
    {
        var readItems = List(read);
        return json =>
            json.Object("list")
                .Required(name, field =>
                    field.IsList
                        ? readItems(field)
                        : field.Object("page").Required("data", readItems)
                );
    }

    public static JsonRead<IReadOnlyDictionary<string, T>> Map<T>(JsonRead<T> read) =>
        json =>
        {
            var field = json.Field + "{}";
            return json.Members(member => read(new JsonInput(member.Value, json.Model, field)));
        };

    /// <summary>Reads an object with the fields of a model.</summary>
    public JsonObjectInput Object(string name)
    {
        RequireObject();
        return new JsonObjectInput(Value, name);
    }

    private ReadOnlyDictionary<string, T> Members<T>(Func<JsonProperty, T> read)
    {
        RequireObject();
        var members = new Dictionary<string, T>();
        foreach (var member in Value.EnumerateObject())
        {
            members.Add(NameOf(member), read(member));
        }
        return members.AsReadOnly();
    }

    private string NameOf(JsonProperty member)
    {
        try
        {
            return member.Name;
        }
        catch (InvalidOperationException)
        {
            throw Problem(PermitJson.NotUnicode);
        }
    }

    private void RequireObject()
    {
        if (Value.ValueKind != JsonValueKind.Object)
        {
            throw Problem("must be an object");
        }
    }

    private JsonException Problem(string problem)
    {
        // The body itself has no field, or only the marks of an item.
        var separator = Field.Length == 0 || Field[0] is '[' or '{' ? "" : ".";
        return new JsonException($"{Model}{separator}{Field} {problem}");
    }
}
