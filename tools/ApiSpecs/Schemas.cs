using System.Text.Json;
using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>
/// Finds the schemas that operations use, and reads what a schema says about a property.
/// </summary>
internal static class Schemas
{
    private const string Reference = "#/components/schemas/";

    private static readonly string[] Forms =
    [
        "type",
        "$ref",
        "anyOf",
        "oneOf",
        "allOf",
        "not",
        "enum",
        "const",
    ];

    /// <summary>What a definition that has a short form does not have.</summary>
    private static readonly string[] Unknown = ["oneOf", "allOf", "properties"];

    public static JsonObject All(JsonObject spec) =>
        spec["components"]?["schemas"]?.AsObject() ?? [];

    /// <summary>
    /// Returns every schema that the request bodies of the routes hold, at any depth.
    /// </summary>
    public static SortedSet<string> OfRequests(JsonObject spec, HashSet<string> routes)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var operation in Operation.Of(spec))
        {
            if (routes.Contains(operation.Route))
            {
                Collect(operation.Definition["requestBody"], All(spec), names);
            }
        }
        return names;
    }

    /// <summary>
    /// Returns the properties of a schema that the documentation of the API shows.
    /// </summary>
    public static IEnumerable<(string Name, JsonObject Definition)> ShownProperties(
        JsonObject schema
    ) =>
        (schema["properties"]?.AsObject() ?? [])
            .Select(property => (property.Key, property.Value!.AsObject()))
            .Where(property => !property.Item2.ContainsKey("hidden_from_schema"));

    /// <summary>Returns the names of the properties that must be there.</summary>
    public static HashSet<string> Required(JsonObject schema) =>
        [.. (schema["required"]?.AsArray() ?? []).Select(name => name!.GetValue<string>())];

    /// <summary>
    /// Returns whether a value can be anything, because nothing says what it is.
    /// </summary>
    public static bool IsAny(JsonObject schema) => !Forms.Any(schema.ContainsKey);

    public static bool IsNullable(JsonObject schema) =>
        schema["anyOf"] is JsonArray forms
        && forms.Any(form => JsonText.Member(form!.AsObject(), "type") == "null");

    /// <summary>
    /// Returns the form of a value in short: a type or the name of a schema, <c>[string]</c> for
    /// a list, <c>{string}</c> for a map, <c>password</c> for what the spec marks as one,
    /// <c>'a' | 'b'</c> for the only values, <c>any</c>, or several with <c>|</c> between them. A
    /// form that it does not know is the text of the definition.
    /// </summary>
    public static string Form(JsonObject definition)
    {
        if (definition["anyOf"] is JsonArray forms)
        {
            return string.Join(" | ", forms.Select(form => Form(form!.AsObject())));
        }
        if (definition.ContainsKey("$ref"))
        {
            return string.Concat(References(definition));
        }
        if (IsAny(definition))
        {
            return "any";
        }
        var type = JsonText.Member(definition, "type");
        if (type is null || Unknown.Any(definition.ContainsKey))
        {
            return definition.ToJsonString();
        }
        if (type == "array" && definition["items"] is JsonObject items)
        {
            return $"[{Form(items)}]";
        }
        if (type == "object")
        {
            return $"{{{string.Join(" | ", FormsOfValues(definition))}}}";
        }
        if (IsPassword(definition))
        {
            return "password";
        }
        return definition["enum"] is JsonArray values
            ? string.Join(" | ", values.Select(value => $"'{value}'"))
            : type;
    }

    /// <summary>Returns the texts in the list of values of a definition.</summary>
    public static IReadOnlyList<string> Values(JsonObject definition) =>
        [
            .. (definition["enum"] as JsonArray ?? [])
                .Where(value => value?.GetValueKind() == JsonValueKind.String)
                .Select(value => value!.GetValue<string>()),
        ];

    /// <summary>Returns whether the spec marks a value, or one in it, as a password.</summary>
    public static bool IsPassword(JsonNode? definition) =>
        definition switch
        {
            JsonArray items => items.Any(IsPassword),
            JsonObject members => JsonText.Member(members, "format") == "password"
                || JsonText.Member(members, "writeOnly") == "true"
                || members.Any(member => IsPassword(member.Value)),
            _ => false,
        };

    /// <summary>
    /// Returns the schemas that a part of a spec names itself, and not those that they name.
    /// </summary>
    public static SortedSet<string> References(JsonNode? json)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        if (json is JsonArray items)
        {
            foreach (var item in items)
            {
                names.UnionWith(References(item));
            }
        }
        else if (json is JsonObject members)
        {
            foreach (var (key, value) in members)
            {
                if (key == "$ref")
                {
                    names.Add(value!.GetValue<string>()[Reference.Length..]);
                }
                else
                {
                    names.UnionWith(References(value));
                }
            }
        }
        return names;
    }

    /// <summary>Makes a part of a spec name another schema in place of one.</summary>
    public static void Redirect(JsonNode? json, string schema, string other)
    {
        if (json is JsonArray items)
        {
            foreach (var item in items)
            {
                Redirect(item, schema, other);
            }
        }
        else if (json is JsonObject members)
        {
            if (JsonText.Member(members, "$ref") == Reference + schema)
            {
                members["$ref"] = Reference + other;
            }
            foreach (var (_, value) in members)
            {
                Redirect(value, schema, other);
            }
        }
    }

    private static SortedSet<string> FormsOfValues(JsonObject definition)
    {
        var forms = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var (_, value) in definition["patternProperties"]?.AsObject() ?? [])
        {
            forms.Add(Form(value!.AsObject()));
        }
        var others = definition["additionalProperties"];
        if (others is JsonObject other)
        {
            forms.Add(Form(other));
        }
        else if (forms.Count == 0 || others?.GetValue<bool>() == true)
        {
            forms.Add("any");
        }
        return forms;
    }

    private static void Collect(JsonNode? json, JsonObject schemas, SortedSet<string> names)
    {
        foreach (var name in References(json))
        {
            if (names.Add(name))
            {
                Collect(schemas[name], schemas, names);
            }
        }
    }
}
