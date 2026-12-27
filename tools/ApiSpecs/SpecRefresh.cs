using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ApiSpecs;

/// <summary>
/// Pins the current version of one spec and records its source. It sends no credentials.
/// </summary>
internal static partial class SpecRefresh
{
    private const string Script = "dump_pdp_spec.py";
    private const string SpecLine = "SPEC:";

    /// <summary>
    /// A redirect is not followed, because the recorded URL has to be the one that serves the spec.
    /// </summary>
    public static HttpClient CreateClient() =>
        new(new SocketsHttpHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromMinutes(1),
        };

    /// <summary>Fetches and pins one spec, and returns whether it changed.</summary>
    /// <param name="directory">The directory of the pinned specs.</param>
    /// <param name="name">One of <see cref="PinnedSpecs.Names"/>.</param>
    /// <param name="image">Another image for the container PDP than the recorded one.</param>
    /// <param name="cancellationToken">Stops the download or the container.</param>
    public static async Task<string> RunAsync(
        string directory,
        string name,
        string? image,
        CancellationToken cancellationToken
    )
    {
        var source = SourceOf(JsonText.Read(PinnedSpecs.SourcesFile(directory)), name);
        string raw;
        if (name == PinnedSpecs.PdpContainer)
        {
            image ??= JsonText.Member(source, "image") ?? "";
            source["image"] = image;
            raw = await ReadFromImageAsync(image, cancellationToken);
        }
        else
        {
            using var http = CreateClient();
            raw = await DownloadAsync(http, UrlOf(source), cancellationToken);
        }
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return $"{name}: {Pin(directory, name, raw, source, today)}";
    }

    /// <summary>
    /// Writes the spec and its record, unless the normalized spec and its source are unchanged.
    /// </summary>
    public static string Pin(
        string directory,
        string name,
        string raw,
        JsonObject source,
        string today
    )
    {
        var spec = ParseSpec(name, raw);
        var sources = JsonText.Read(PinnedSpecs.SourcesFile(directory));
        var text = SpecNormalizer.Normalize(spec);
        var sha256 = JsonText.Sha256(text);
        if (
            JsonNode.DeepEquals(source, sources[name])
            && sha256 == JsonText.Member(source, "sha256")
        )
        {
            return "unchanged";
        }
        var record = source.DeepClone();
        record["fetched"] = today;
        record["sourceSha256"] = JsonText.Sha256(raw);
        record["sha256"] = sha256;
        record["operations"] = Operation.Of(spec).Count();
        sources[name] = record;
        File.WriteAllText(PinnedSpecs.FileOf(directory, name), text);
        File.WriteAllText(PinnedSpecs.SourcesFile(directory), JsonText.Write(sources));
        return "updated. Review the diff, then run check.";
    }

    /// <summary>Reads a fetched document, and refuses one that is no spec.</summary>
    public static JsonObject ParseSpec(string name, string raw)
    {
        var spec = JsonText.Parse(raw);
        return
            spec.ContainsKey("openapi") && spec["paths"] is JsonObject && Operation.Of(spec).Any()
            ? spec
            : throw new InvalidDataException($"The document fetched for {name} is no spec.");
    }

    public static JsonObject SourceOf(JsonObject sources, string name) =>
        sources[name] as JsonObject
        ?? throw new InvalidDataException($"sources.json has no record of {name}.");

    public static Uri UrlOf(JsonObject source) =>
        new(
            JsonText.Member(source, "url")
                ?? throw new InvalidDataException("A record in sources.json has no url.")
        );

    public static async Task<string> DownloadAsync(
        HttpClient http,
        Uri url,
        CancellationToken cancellationToken
    )
    {
        using var response = await http.GetAsync(url, cancellationToken);
        return response.StatusCode == HttpStatusCode.OK
            ? await response.Content.ReadAsStringAsync(cancellationToken)
            : throw new HttpRequestException($"GET {url} answered {(int)response.StatusCode}.");
    }

    /// <summary>
    /// Asks the code of the PDP for its spec inside the image, which has no network and no key.
    /// </summary>
    private static async Task<string> ReadFromImageAsync(
        string image,
        CancellationToken cancellationToken
    )
    {
        if (!Image().IsMatch(image))
        {
            throw new ArgumentException(
                $"The image must be permitio/pdp-v2:TAG@sha256:DIGEST, not {image}"
            );
        }
        string[] arguments =
        [
            "run",
            "--rm",
            "-i",
            "--network",
            "none",
            "--entrypoint",
            "python",
            image,
            "-",
        ];
        using var docker = Process.Start(
            new ProcessStartInfo("docker", arguments)
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
            }
        )!;
        await using (var script = typeof(SpecRefresh).Assembly.GetManifestResourceStream(Script)!)
        {
            await script.CopyToAsync(docker.StandardInput.BaseStream, cancellationToken);
        }
        docker.StandardInput.Close();
        var output = await docker.StandardOutput.ReadToEndAsync(cancellationToken);
        await docker.WaitForExitAsync(cancellationToken);
        var line = output
            .Split('\n')
            .FirstOrDefault(line => line.StartsWith(SpecLine, StringComparison.Ordinal));
        return line?[SpecLine.Length..]
            ?? throw new InvalidDataException(
                $"{image} printed no spec (exit {docker.ExitCode}):\n{output}"
            );
    }

    [GeneratedRegex(@"\Apermitio/pdp-v2:[A-Za-z0-9_.-]+@sha256:[0-9a-f]{64}\z")]
    private static partial Regex Image();
}
