using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>
/// Gives a spec one form, so that a diff between two versions shows only what changed.
/// </summary>
/// <remarks>
/// Keys are sorted. Examples are left out, because the API invents new IDs for them each time one
/// of its servers starts. Descriptions stay: the models take their documentation from them.
/// </remarks>
internal static class SpecNormalizer
{
    private static readonly HashSet<string> Examples = ["example", "examples"];

    // These hold application values, in which "example" is not a keyword.
    private static readonly HashSet<string> Values = ["default", "enum", "const"];

    // These map names to objects, so a name such as "example" in them is not a keyword.
    private static readonly HashSet<string> NameMaps =
    [
        "properties",
        "patternProperties",
        "$defs",
        "schemas",
        "paths",
        "responses",
        "content",
        "headers",
        "securitySchemes",
    ];

    public static string Normalize(JsonObject spec) =>
        JsonText.Write(Sorted(spec, KeywordValue, key => !Examples.Contains(key)));

    private static JsonObject Sorted(
        JsonObject json,
        Func<string, JsonNode?, JsonNode?> value,
        Func<string, bool> isKept
    )
    {
        var sorted = new JsonObject();
        foreach (var (key, member) in json.OrderBy(member => member.Key, StringComparer.Ordinal))
        {
            if (isKept(key))
            {
                sorted.Add(key, value(key, member));
            }
        }
        return sorted;
    }

    private static JsonNode? KeywordValue(string key, JsonNode? value)
    {
        if (Values.Contains(key))
        {
            return Plain(value);
        }
        return NameMaps.Contains(key) && value is JsonObject named
            ? Sorted(named, (_, member) => Definition(member), _ => true)
            : Definition(value);
    }

    private static JsonNode? Definition(JsonNode? json) =>
        json switch
        {
            JsonObject definition => Sorted(definition, KeywordValue, key =>
                !Examples.Contains(key)
            ),
            JsonArray items => new JsonArray([.. items.Select(Definition)]),
            _ => json?.DeepClone(),
        };

    private static JsonNode? Plain(JsonNode? json) =>
        json switch
        {
            JsonObject value => Sorted(value, (_, member) => Plain(member), _ => true),
            JsonArray items => new JsonArray([.. items.Select(Plain)]),
            _ => json?.DeepClone(),
        };
}
