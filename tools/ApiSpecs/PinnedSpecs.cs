using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>
/// The committed specs, and the record in sources.json of where each one came from.
/// </summary>
internal static class PinnedSpecs
{
    public const string ControlPlane = "control-plane";
    public const string PdpContainer = "pdp-container";
    public const string PdpCloud = "pdp-cloud";

    public static readonly IReadOnlyList<string> Names = [ControlPlane, PdpContainer, PdpCloud];

    public static string FileOf(string directory, string name) =>
        Path.Combine(directory, name + ".json");

    public static string SourcesFile(string directory) => Path.Combine(directory, "sources.json");

    /// <summary>
    /// Reads the specs as pinned, and adds a problem for each that its record does not match.
    /// </summary>
    public static Dictionary<string, JsonObject> Load(string directory, List<string> problems)
    {
        var sources = JsonText.Read(SourcesFile(directory));
        var specs = new Dictionary<string, JsonObject>();
        foreach (var name in Names)
        {
            var text = File.ReadAllText(FileOf(directory, name));
            var spec = JsonText.Read(FileOf(directory, name));
            specs.Add(name, spec);
            if (sources[name] is not JsonObject source)
            {
                problems.Add($"sources.json has no record of {name}.");
                continue;
            }
            if (JsonText.Sha256(text) != JsonText.Member(source, "sha256"))
            {
                problems.Add(
                    $"{name}.json does not match its SHA-256 in sources.json. Pinned "
                        + "specs are not edited by hand: use refresh, or corrections.json."
                );
            }
            if (text != SpecNormalizer.Normalize(spec))
            {
                problems.Add($"{name}.json is not in normal form. Pin it with refresh.");
            }
        }
        return specs;
    }
}
