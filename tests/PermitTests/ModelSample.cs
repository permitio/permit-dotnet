using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>
/// One line of model-samples.json: a JSON value with every field of a model. It creates, reads,
/// writes and takes apart the model with reflection, so that one test covers all of them.
/// </summary>
internal sealed class ModelSample
{
    private const BindingFlags Hidden =
        BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DoNotWrapExceptions;

    private readonly JsonObject row;
    private readonly Type type;

    private ModelSample(JsonObject row)
    {
        this.row = row;
        Name = row["class"]!.GetValue<string>();
        type = typeof(UserRead).Assembly.GetType($"PermitSDK.Api.{Name}", throwOnError: true)!;
    }

    public static IReadOnlyDictionary<string, ModelSample> All { get; } =
        JsonNode
            .Parse(File.ReadAllText(Repository.PathOf("tests/PermitTests/model-samples.json")))!
            .AsArray()
            .Select(row => new ModelSample(row!.AsObject()))
            .ToDictionary(sample => sample.Name);

    public string Name { get; }

    public bool IsRequest => row["request"]!.GetValue<bool>();

    public bool IsReply => row["reply"]!.GetValue<bool>();

    /// <summary>The JSON names of the fields that must be there.</summary>
    public HashSet<string> Required => ListOf("required");

    /// <summary>The JSON names of the fields whose property can be null.</summary>
    public HashSet<string> Nullable => ListOf("nullable");

    /// <summary>The JSON names of the fields with a property that clears them.</summary>
    public HashSet<string> Clear => ListOf("clear");

    /// <summary>A copy of the JSON value.</summary>
    public JsonObject Json => row["json"]!.DeepClone().AsObject();

    public PropertyInfo PropertyOf(string field) =>
        type.GetProperty(row["names"]![field]!.GetValue<string>())!;

    public object Read(JsonNode json) => Read(json.ToJsonString());

    public object Read(string json)
    {
        var read = type.GetMethod("ReadJson", Hidden)!.CreateDelegate<JsonRead<object>>();
        return PermitJson.Read(Encoding.UTF8.GetBytes(json), read);
    }

    public JsonObject Write(object model)
    {
        var write = type.GetMethod("WriteJson", Hidden)!;
        var body = PermitJson.Write(model, (json, value) =>
            write.Invoke(null, Hidden, null, [json, value], null)
        );
        return JsonNode.Parse(body)!.AsObject();
    }

    /// <summary>
    /// Creates a model as a caller does, with the fields that the JSON value has.
    /// </summary>
    public object Create(JsonObject json, params string[] clear)
    {
        var model = Activator.CreateInstance(type)!;
        foreach (var (field, value) in json)
        {
            var property = PropertyOf(field);
            property.SetValue(model, value is null ? null : ValueOf(property.PropertyType, value));
        }
        foreach (var field in clear)
        {
            type.GetProperty($"Clear{PropertyOf(field).Name}")!.SetValue(model, true);
        }
        return model;
    }

    /// <summary>Returns the JSON of what the properties of a model return.</summary>
    public static JsonNode? JsonOf(object? value) =>
        value switch
        {
            null => null,
            string text => JsonValue.Create(text),
            long number => JsonValue.Create(number),
            bool boolean => JsonValue.Create(boolean),
            DateTimeOffset time => JsonValue.Create(
                time.UtcDateTime.ToString(
                    "yyyy-MM-ddTHH:mm:ss.FFFFFFFZ",
                    CultureInfo.InvariantCulture
                )
            ),
            JsonElement element => JsonNode.Parse(element.GetRawText()),
            Secret secret => JsonValue.Create(secret.Reveal()),
            ProxyConfigSecret secret => JsonValue.Create(secret.RevealText()),
            IDictionary members => new JsonObject(
                members
                    .Keys.Cast<string>()
                    .Select(name => KeyValuePair.Create(name, JsonOf(members[name])))
            ),
            IEnumerable items => new JsonArray([.. items.Cast<object?>().Select(JsonOf)]),
            _ when All.TryGetValue(value.GetType().Name, out var sample) => new JsonObject(
                sample.Json.Select(field =>
                    KeyValuePair.Create(
                        field.Key,
                        JsonOf(sample.PropertyOf(field.Key).GetValue(value))
                    )
                )
            ),
            _ => JsonValue.Create(value.ToString()),
        };

    public override string ToString() => Name;

    /// <summary>Returns a .NET value for a property, from its JSON.</summary>
    private static object ValueOf(Type type, JsonNode json)
    {
        type = System.Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(string))
        {
            return json.GetValue<string>();
        }
        if (type == typeof(long))
        {
            return json.GetValue<long>();
        }
        if (type == typeof(bool))
        {
            return json.GetValue<bool>();
        }
        if (type == typeof(IReadOnlyDictionary<string, object?>))
        {
            return json.AsObject()
                .ToDictionary(member => member.Key, member => (object?)member.Value);
        }
        if (type == typeof(ProxyConfigSecret))
        {
            // One that was read does not set the auth mechanism. SecretTests cover the others.
            var body = Encoding.UTF8.GetBytes(json.ToJsonString());
            return PermitJson.Read(body, ProxyConfigSecret.ReadJson);
        }
        if (type.IsGenericType)
        {
            return CollectionOf(type, json);
        }
        return json is JsonObject members
            ? All[type.Name].Create(members)
            : Activator.CreateInstance(type, json.GetValue<string>())!;
    }

    private static object CollectionOf(Type type, JsonNode json)
    {
        var item = type.GetGenericArguments()[^1];
        if (type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
        {
            // The API can take one text for a list of texts, and the SDK always sends a list.
            List<JsonNode?> values = json is JsonArray array ? [.. array] : [json];
            var items = Array.CreateInstance(item, values.Count);
            for (var i = 0; i < values.Count; i++)
            {
                items.SetValue(ValueOf(item, values[i]!), i);
            }
            return items;
        }
        var members = (IDictionary)
            Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), item))!;
        foreach (var (name, value) in json.AsObject())
        {
            members.Add(name, ValueOf(item, value!));
        }
        return members;
    }

    private HashSet<string> ListOf(string key) =>
        [.. row[key]!.AsArray().Select(name => name!.GetValue<string>())];
}
