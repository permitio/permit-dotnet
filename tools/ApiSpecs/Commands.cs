using System.Text.Json;

namespace ApiSpecs;

/// <summary>The commands of the tool.</summary>
/// <param name="output">Where a result goes.</param>
/// <param name="error">Where a problem goes.</param>
/// <param name="imageTags">Where Docker Hub lists the tags of the PDP image.</param>
internal sealed class Commands(TextWriter output, TextWriter error, Uri imageTags)
{
    private const int Done = 0;
    private const int Problems = 1;
    private const int Failed = 2;

    private const string Usage = """
        Usage: dotnet run --project tools/ApiSpecs -- COMMAND [--specs DIRECTORY]

          check                      Compare operations.json with the pinned specs and methods.json
          refresh SPEC               Pin the published version of control-plane, pdp-cloud or
                                     pdp-container
            --image IMAGE              Read pdp-container from permitio/pdp-v2:TAG@sha256:DIGEST
          generate                   Write the models and routes of the SDK, and the samples
                                     for tests
          check-models               Compare the committed models and routes with the generated ones
            --repository DIRECTORY     The repository, in place of the current directory
          compare                    Compare the pinned specs with the published ones
            --output FILE              Append the result for a workflow
            --summary FILE             Append the changes as Markdown

        The directory is api-specs unless --specs names another one.
        """;

    /// <summary>
    /// Returns 0, or 1 when a check finds a problem or compare cannot compare a spec, or 2 when
    /// the arguments are wrong or the command cannot do its work.
    /// </summary>
    public async Task<int> RunAsync(string[] args, CancellationToken cancellationToken)
    {
        if (Arguments.Parse(args) is not { } arguments)
        {
            error.WriteLine(Usage);
            return Failed;
        }
        try
        {
            return arguments.Command switch
            {
                "check" => Check(arguments.Specs),
                "generate" or "check-models" => Models(arguments),
                "refresh" => await RefreshAsync(arguments, cancellationToken),
                _ => await CompareAsync(arguments, cancellationToken),
            };
        }
        catch (Exception e)
            when (e
                    is IOException
                        or InvalidDataException
                        or JsonException
                        or HttpRequestException
                        or ArgumentException
                        or TaskCanceledException { InnerException: TimeoutException }
            )
        {
            error.WriteLine(e.Message);
            return Failed;
        }
    }

    private int Check(string specs)
    {
        var problems = SpecCheck.Run(specs);
        if (problems.Count == 0)
        {
            output.WriteLine(SpecCheck.Summary(specs));
            return Done;
        }
        return Report(problems, specs);
    }

    private int Models(Arguments arguments)
    {
        var repository = arguments.Option("--repository") ?? ".";
        var problems = new List<string>();
        var files = ModelGenerator.Generate(arguments.Specs, problems);
        if (problems.Count > 0)
        {
            return Report(problems, arguments.Specs);
        }
        if (arguments.Command == "generate")
        {
            ModelGenerator.Write(repository, files);
            output.WriteLine($"Wrote {files.Count} files.");
            return Done;
        }
        problems = ModelGenerator.Compare(repository, files);
        if (problems.Count > 0)
        {
            return Report(problems, "the generated files");
        }
        output.WriteLine($"{files.Count} generated files are up to date.");
        return Done;
    }

    private int Report(List<string> problems, string place)
    {
        foreach (var problem in problems)
        {
            error.WriteLine(problem);
        }
        var count = problems.Count == 1 ? "1 problem" : $"{problems.Count} problems";
        error.WriteLine($"{count} in {place}. See api-specs/README.md.");
        return Problems;
    }

    private async Task<int> RefreshAsync(Arguments arguments, CancellationToken cancellationToken)
    {
        output.WriteLine(
            await SpecRefresh.RunAsync(
                arguments.Specs,
                arguments.Spec!,
                arguments.Option("--image"),
                cancellationToken
            )
        );
        return Done;
    }

    private async Task<int> CompareAsync(Arguments arguments, CancellationToken cancellationToken)
    {
        using var http = SpecRefresh.CreateClient();
        var results = await SpecComparison.RunAsync(
            arguments.Specs,
            http,
            imageTags,
            cancellationToken
        );
        var summary = SpecComparison.Summary(results);
        output.Write(summary);
        if (arguments.Option("--output") is { } outputFile)
        {
            File.AppendAllText(outputFile, SpecComparison.Output(results));
        }
        if (arguments.Option("--summary") is { } summaryFile)
        {
            File.AppendAllText(summaryFile, summary);
        }
        var unknown = results
            .Where(result => result.State == SpecComparison.Unknown)
            .Select(result => result.Spec)
            .ToList();
        if (unknown.Count == 0)
        {
            return Done;
        }
        error.WriteLine($"Could not compare {string.Join(", ", unknown)}.");
        return Problems;
    }

    /// <summary>The arguments of one call.</summary>
    /// <param name="Command">The name of the command.</param>
    /// <param name="Spec">The spec to refresh, or null for another command.</param>
    /// <param name="Options">The options by their name, such as --specs.</param>
    private sealed record Arguments(
        string Command,
        string? Spec,
        Dictionary<string, string> Options
    )
    {
        public string Specs => Option("--specs") ?? "api-specs";

        public string? Option(string name) => Options.GetValueOrDefault(name);

        /// <summary>Returns null when the arguments are wrong.</summary>
        public static Arguments? Parse(string[] args)
        {
            var (spec, known) = args switch
            {
                ["check", ..] => (null, new[] { "--specs" }),
                ["generate" or "check-models", ..] => (null, ["--specs", "--repository"]),
                ["compare", ..] => (null, ["--specs", "--output", "--summary"]),
                ["refresh", PinnedSpecs.PdpContainer, ..] => (
                    PinnedSpecs.PdpContainer,
                    ["--specs", "--image"]
                ),
                ["refresh", var name, ..] when PinnedSpecs.Names.Contains(name) => (
                    name,
                    ["--specs"]
                ),
                _ => ((string?)null, Array.Empty<string>()),
            };
            var rest = args[(spec is null ? Math.Min(1, args.Length) : 2)..];
            var options = new Dictionary<string, string>();
            foreach (var option in rest.Chunk(2))
            {
                if (
                    option.Length < 2
                    || !known.Contains(option[0])
                    || !options.TryAdd(option[0], option[1])
                )
                {
                    return null;
                }
            }
            return known.Length == 0 ? null : new Arguments(args[0], spec, options);
        }
    }
}
