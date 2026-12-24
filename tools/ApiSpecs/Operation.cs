using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ApiSpecs;

/// <summary>One operation of a spec.</summary>
/// <param name="Route">The HTTP method and the path, as the spec writes them.</param>
/// <param name="Id">The operationId.</param>
/// <param name="Stage">
/// "deprecated" when the spec says so, else "early-access" when its summary or a tag says EAP,
/// else "stable".
/// </param>
/// <param name="Definition">The operation as the spec has it.</param>
internal sealed partial record Operation(
    string Route,
    string? Id,
    string Stage,
    JsonObject Definition
)
{
    /// <summary>
    /// Marks a path that takes any method. A correction may use it. OpenAPI has no such key.
    /// </summary>
    private const string AnyMethod = "x-any-method";

    private static readonly HashSet<string> Methods =
    [
        "get",
        "put",
        "post",
        "delete",
        "patch",
        "head",
        "options",
        "trace",
        AnyMethod,
    ];

    public static IEnumerable<Operation> Of(JsonObject spec)
    {
        foreach (var (path, item) in spec["paths"]!.AsObject())
        {
            foreach (var (key, value) in item!.AsObject())
            {
                if (Methods.Contains(key))
                {
                    var method = key == AnyMethod ? "ANY" : key.ToUpperInvariant();
                    var definition = value!.AsObject();
                    yield return new Operation(
                        $"{method} {path}",
                        JsonText.Member(definition, "operationId"),
                        StageOf(definition),
                        definition
                    );
                }
            }
        }
    }

    private static string StageOf(JsonObject definition)
    {
        if (definition["deprecated"]?.GetValue<bool>() == true)
        {
            return "deprecated";
        }
        var tags = definition["tags"]?.AsArray() ?? [];
        return tags.Append(definition["summary"])
            .Any(text => text is not null && EarlyAccess().IsMatch(text.GetValue<string>()))
            ? "early-access"
            : "stable";
    }

    [GeneratedRegex(@"\bEAP\b")]
    private static partial Regex EarlyAccess();
}
