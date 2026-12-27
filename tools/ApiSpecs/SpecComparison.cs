using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ApiSpecs;

/// <summary>What the comparison of one spec found.</summary>
/// <param name="Spec">The name of the spec.</param>
/// <param name="State">"same", "changed", or "unknown" when it could not be compared.</param>
/// <param name="Summary">What changed, in a few words, or why there is no result.</param>
/// <param name="Details">One line for each change.</param>
internal sealed record SpecResult(
    string Spec,
    string State,
    string Summary,
    IReadOnlyList<string> Details
);

/// <summary>
/// Compares the pinned specs with the published ones. It only reports, and changes no pinned file.
/// It sends no credentials.
/// </summary>
/// <remarks>
/// The container PDP publishes its spec only from its image, so for that one it compares the pinned
/// image with the tag latest.
/// </remarks>
internal static partial class SpecComparison
{
    public const string Same = "same";
    public const string Changed = "changed";
    public const string Unknown = "unknown";

    public static readonly Uri ImageTags = new(
        "https://hub.docker.com/v2/repositories/permitio/pdp-v2/tags?page_size=100"
    );

    public static async Task<List<SpecResult>> RunAsync(
        string directory,
        HttpClient http,
        Uri imageTags,
        CancellationToken cancellationToken
    )
    {
        var sources = JsonText.Read(PinnedSpecs.SourcesFile(directory));
        var results = new List<SpecResult>();
        foreach (var name in PinnedSpecs.Names)
        {
            try
            {
                var source = SpecRefresh.SourceOf(sources, name);
                results.Add(
                    name == PinnedSpecs.PdpContainer
                        ? CompareImage(
                            JsonText.Member(source, "image") ?? "",
                            await SpecRefresh.DownloadAsync(http, imageTags, cancellationToken)
                        )
                        : CompareSpec(
                            name,
                            File.ReadAllText(PinnedSpecs.FileOf(directory, name)),
                            await SpecRefresh.DownloadAsync(
                                http,
                                SpecRefresh.UrlOf(source),
                                cancellationToken
                            )
                        )
                );
            }
            // Whatever a server sends, the other specs are still compared.
            catch (Exception e) when (!cancellationToken.IsCancellationRequested)
            {
                results.Add(new SpecResult(name, Unknown, e.Message, []));
            }
        }
        return results;
    }

    /// <summary>
    /// Returns the line for GITHUB_OUTPUT, a check report for permitio/actions/slack-notify. It
    /// leaves out the details, which can be long.
    /// </summary>
    public static string Output(IReadOnlyList<SpecResult> results)
    {
        var changed = new JsonArray();
        var unknown = new List<string>();
        foreach (var result in results)
        {
            if (result.State == Changed)
            {
                changed.Add((JsonNode)$"`{result.Spec}`: {result.Summary}");
            }
            else if (result.State == Unknown)
            {
                unknown.Add($"{result.Spec} was not compared: {OneLine(result.Summary)}");
            }
        }
        var unchanged = unknown.Count == 0 ? "passed" : "unknown";
        var report = new JsonObject
        {
            ["result"] = changed.Count == 0 ? unchanged : "found",
            ["reason"] = string.Join("; ", unknown),
            ["lines"] = changed,
        };
        return $"report={report.ToJsonString()}\n";
    }

    /// <summary>Returns the results with their details as Markdown.</summary>
    public static string Summary(IReadOnlyList<SpecResult> results)
    {
        var text = new StringBuilder("## Published API specs\n");
        foreach (var result in results)
        {
            var found = result.State switch
            {
                Same => "same as pinned",
                Changed => $"changed: {Code(result.Summary)}",
                _ => $"not compared: {Code(result.Summary)}",
            };
            text.Append("\n**").Append(result.Spec).Append("**: ").Append(found).Append('\n');
            if (result.Details.Count > 0)
            {
                text.Append('\n');
            }
            foreach (var detail in result.Details)
            {
                text.Append("- ").Append(Code(detail)).Append('\n');
            }
        }
        return text.ToString();
    }

    private static SpecResult CompareSpec(string name, string pinnedText, string raw)
    {
        var liveText = SpecNormalizer.Normalize(SpecRefresh.ParseSpec(name, raw));
        if (liveText == pinnedText)
        {
            return new SpecResult(name, Same, "", []);
        }
        var pinned = JsonText.Parse(pinnedText);
        var live = JsonText.Parse(liveText);
        List<(string Change, string Name)> changes =
        [
            .. Differences("operation", OperationsOf(pinned), OperationsOf(live)),
            .. Differences("schema", Schemas.All(pinned), Schemas.All(live)),
        ];
        var counts = changes
            .GroupBy(change => change.Change)
            .Select(group =>
                $"{group.Count()} {(group.Count() == 1 ? group.Key : group.Key.Replace(" ", "s "))}"
            );
        return new SpecResult(
            name,
            Changed,
            changes.Count == 0 ? "other parts changed" : string.Join(", ", counts),
            [.. changes.Select(change => $"{change.Change}: {change.Name}")]
        );
    }

    private static Dictionary<string, JsonNode?> OperationsOf(JsonObject spec) =>
        Operation
            .Of(spec)
            .ToDictionary(
                operation => operation.Route,
                operation => (JsonNode?)operation.Definition
            );

    private static IEnumerable<(string Change, string Name)> Differences(
        string kind,
        IDictionary<string, JsonNode?> pinned,
        IDictionary<string, JsonNode?> live
    )
    {
        var added = live.Keys.Where(key => !pinned.ContainsKey(key));
        var removed = pinned.Keys.Where(key => !live.ContainsKey(key));
        var changed = pinned.Keys.Where(key =>
            live.TryGetValue(key, out var value) && !JsonNode.DeepEquals(value, pinned[key])
        );
        return
        [
            .. added.Order(StringComparer.Ordinal).Select(name => ($"{kind} added", name)),
            .. removed.Order(StringComparer.Ordinal).Select(name => ($"{kind} removed", name)),
            .. changed.Order(StringComparer.Ordinal).Select(name => ($"{kind} changed", name)),
        ];
    }

    private static SpecResult CompareImage(string image, string raw)
    {
        var pinnedDigest = image[(image.IndexOf('@') + 1)..];
        var pinnedTag = image[(image.IndexOf(':') + 1)..image.IndexOf('@')];
        var tags = JsonText
            .Objects(JsonText.Parse(raw), "results")
            .Select(tag =>
                (Name: JsonText.Member(tag, "name"), Digest: JsonText.Member(tag, "digest"))
            )
            .ToList();
        var latest = tags.FirstOrDefault(tag => tag.Name == "latest").Digest;
        if (latest is null || !Digest().IsMatch(latest))
        {
            throw new InvalidDataException("Docker Hub gave no digest for the tag latest.");
        }
        if (latest == pinnedDigest)
        {
            return new SpecResult(PinnedSpecs.PdpContainer, Same, "", []);
        }
        var names = tags.Where(tag => tag.Digest == latest && tag.Name != "latest")
            .Select(tag => tag.Name)
            .ToList();
        var newest = names.Count == 0 ? "an image without another tag" : string.Join(", ", names);
        return new SpecResult(
            PinnedSpecs.PdpContainer,
            Changed,
            $"pinned {pinnedTag}, and latest is {newest}",
            [$"latest: permitio/pdp-v2@{latest}"]
        );
    }

    /// <summary>
    /// Keeps text from outside on one line, and from formatting itself.
    /// </summary>
    private static string Code(string text) => $"`{OneLine(text).Replace('`', '\'')}`";

    private static string OneLine(string text) => Whitespace().Replace(text, " ");

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"\Asha256:[0-9a-f]{64}\z")]
    private static partial Regex Digest();
}
