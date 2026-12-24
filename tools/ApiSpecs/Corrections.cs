using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ApiSpecs;

/// <summary>Applies the reviewed corrections of corrections.json to specs in memory.</summary>
/// <remarks>
/// A change names a place by JSON pointer. With "expect" and "value" it replaces, with "expect"
/// alone it removes, and with "value" alone it adds. It applies only when the spec holds exactly
/// the expected value, or nothing for an addition, so a correction that upstream has made is
/// reported.
/// </remarks>
internal static partial class Corrections
{
    private static readonly HashSet<string> ChangeKeys = ["path", "expect", "value"];

    public static List<string> Apply(
        JsonObject document,
        IReadOnlyDictionary<string, JsonObject> specs
    )
    {
        var problems = new List<string>();
        var ids = new HashSet<string?>();
        foreach (var correction in JsonText.Objects(document, "corrections"))
        {
            var name = $"Correction {JsonText.Member(correction, "id")}";
            if (!JsonText.HasExactly(correction, "id", "spec", "ticket", "reason", "changes"))
            {
                problems.Add(
                    $"{name} must have exactly the keys id, spec, ticket, reason and changes."
                );
                continue;
            }
            if (!ids.Add(JsonText.Member(correction, "id")))
            {
                problems.Add($"{name} is listed twice.");
            }
            if (
                string.IsNullOrWhiteSpace(JsonText.Member(correction, "reason"))
                || !Ticket().IsMatch(JsonText.Member(correction, "ticket") ?? "")
            )
            {
                problems.Add($"{name} needs a reason and a PER ticket.");
            }
            var specName = JsonText.Member(correction, "spec") ?? "";
            if (!specs.TryGetValue(specName, out var spec))
            {
                problems.Add($"{name} names no pinned spec: {specName}");
                continue;
            }
            foreach (var change in JsonText.Objects(correction, "changes"))
            {
                if (Apply(change, spec) is { } problem)
                {
                    problems.Add($"{name} {problem}");
                }
            }
        }
        return problems;
    }

    public static HashSet<string> Ids(JsonObject document) =>
        [
            .. JsonText
                .Objects(document, "corrections")
                .Select(correction => JsonText.Member(correction, "id") ?? ""),
        ];

    /// <summary>
    /// Applies one change and returns null, or returns why it does not apply.
    /// </summary>
    private static string? Apply(JsonObject change, JsonObject spec)
    {
        var pointer = JsonText.Member(change, "path") ?? "";
        var replaces = change.TryGetPropertyValue("expect", out var expect);
        var hasValue = change.TryGetPropertyValue("value", out var value);
        if (
            !pointer.StartsWith('/')
            || !change.All(member => ChangeKeys.Contains(member.Key))
            || !(replaces || hasValue)
        )
        {
            return "has a change without a path, and expect, value or both: "
                + change.ToJsonString();
        }
        string[] tokens = [.. pointer[1..].Split('/').Select(Unescape)];
        JsonNode? parent = spec;
        foreach (var token in tokens[..^1])
        {
            parent = TryChild(parent, token, out var child) ? child : null;
        }
        var key = tokens[^1];
        var exists = TryChild(parent, key, out var current);
        if (!replaces && exists)
        {
            return $"is stale. The spec now has {pointer}.";
        }
        if (replaces && !(exists && JsonNode.DeepEquals(expect, current)))
        {
            return $"is stale. The spec no longer has the expected value at {pointer}.";
        }
        switch (parent)
        {
            case JsonObject members when hasValue:
                members[key] = value?.DeepClone();
                return null;
            case JsonObject members:
                members.Remove(key);
                return null;
            case JsonArray items when exists && hasValue:
                items[IndexOf(key)] = value?.DeepClone();
                return null;
            case JsonArray items when exists:
                items.RemoveAt(IndexOf(key));
                return null;
            default:
                return $"has no object to change at {pointer}.";
        }
    }

    private static bool TryChild(JsonNode? parent, string key, out JsonNode? child)
    {
        child = null;
        if (parent is JsonObject members)
        {
            return members.TryGetPropertyValue(key, out child);
        }
        if (parent is JsonArray items && IndexOf(key) is >= 0 and var index && index < items.Count)
        {
            child = items[index];
            return true;
        }
        return false;
    }

    /// <summary>Returns the index that a part of a pointer names, or -1.</summary>
    private static int IndexOf(string key) =>
        int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var index)
            ? index
            : -1;

    private static string Unescape(string token) => token.Replace("~1", "/").Replace("~0", "~");

    [GeneratedRegex(@"\APER-[0-9]+\z")]
    private static partial Regex Ticket();
}
