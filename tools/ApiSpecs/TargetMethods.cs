using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>
/// The public methods of the SDK in methods.json, and the operation that each one sends.
/// </summary>
internal static class TargetMethods
{
    /// <summary>The service Permit stands for the client itself.</summary>
    private const string ClientPrefix = "Permit.";

    private static readonly HashSet<string> Keys = ["service", "method", "route"];

    /// <summary>
    /// Returns the route of each method, or null for one that sends no request of its own, by its
    /// name such as Users.ListAsync. Adds a problem for each row that is wrong.
    /// </summary>
    public static Dictionary<string, string?> Read(JsonObject document, List<string> problems)
    {
        var methods = new Dictionary<string, string?>();
        foreach (var row in JsonText.Objects(document, "methods"))
        {
            if (NameOf(row) is not { } name)
            {
                problems.Add("methods.json has a row without a service and a method.");
                continue;
            }
            foreach (var (key, _) in row.Where(member => !Keys.Contains(member.Key)))
            {
                problems.Add($"{name}: unknown key {key}.");
            }
            var route = JsonText.Member(row, "route");
            if (!methods.TryAdd(name, route))
            {
                problems.Add($"{name} is listed twice in methods.json.");
            }
            if (route is not null && !name.EndsWith("Async", StringComparison.Ordinal))
            {
                problems.Add($"{name} sends a request, so its name must end in Async.");
            }
        }
        return methods;
    }

    /// <summary>
    /// Returns the service and the method of a row in one text, or null when one is missing.
    /// </summary>
    public static string? NameOf(JsonObject row) =>
        JsonText.Member(row, "service") is { } service
        && JsonText.Member(row, "method") is { } method
            ? $"{service}.{method}"
            : null;

    /// <summary>
    /// Returns the method of a row as a caller writes it, such as <c>permit.Users.ListAsync</c>,
    /// or null when the row has none.
    /// </summary>
    public static string? CallOf(JsonObject row) =>
        NameOf(row) is not { } name ? null
        : name.StartsWith(ClientPrefix, StringComparison.Ordinal)
            ? $"permit.{name[ClientPrefix.Length..]}"
        : $"permit.{name}";
}
