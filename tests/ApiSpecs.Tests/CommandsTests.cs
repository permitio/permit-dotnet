using Xunit;

namespace ApiSpecs.Tests;

public sealed class CommandsTests : IDisposable
{
    private readonly SpecsDirectory specs = new();
    private readonly StringWriter output = new();
    private readonly StringWriter error = new();

    public void Dispose()
    {
        specs.Dispose();
        output.Dispose();
        error.Dispose();
    }

    private Task<int> RunAsync(params string[] args) =>
        new Commands(output, error, new Uri("http://127.0.0.1:1/")).RunAsync(
            args,
            TestContext.Current.CancellationToken
        );

    [Fact]
    public async Task CheckCountsTheOperationsAndMethods()
    {
        Assert.Equal(0, await RunAsync("check", "--specs", specs.Path));
        Assert.Equal(
            "312 operations: 216 covered (177 stable, 39 early access, 11 also through the PDP), "
                + "96 excluded. 253 methods on 28 services and the client.\n",
            output.ToString().ReplaceLineEndings("\n")
        );
        Assert.Empty(error.ToString());
    }

    [Fact]
    public async Task CheckPrintsEachProblemAndFails()
    {
        specs.Edit("operations.json", registry => registry["api"]!.AsArray().RemoveAt(0));
        specs.Edit("methods.json", methods => methods["methods"]!.AsArray().RemoveAt(0));
        Assert.Equal(1, await RunAsync("check", "--specs", specs.Path));
        Assert.Contains("Missing row: GET /v2/activity", error.ToString());
        Assert.Contains("AccessRequests.ApproveAsync is not in methods.json", error.ToString());
        Assert.Contains("2 problems", error.ToString());
        Assert.Empty(output.ToString());
    }

    [Fact]
    public async Task GenerateWritesTheFilesThatCheckModelsAccepts()
    {
        var repository = Directory.CreateTempSubdirectory("generated-").FullName;
        try
        {
            string[] options = ["--specs", specs.Path, "--repository", repository];
            Assert.Equal(0, await RunAsync(["generate", .. options]));
            Assert.Equal(0, await RunAsync(["check-models", .. options]));
            Assert.Matches(
                @"^Wrote \d+ files\.\s+\d+ generated files are up to date\.\s$",
                $"{output}"
            );
            Assert.Empty(error.ToString());

            File.Delete(Path.Combine(repository, ModelGenerator.Models, "UserRead.g.cs"));
            Assert.Equal(1, await RunAsync(["check-models", .. options]));
            Assert.Contains("UserRead.g.cs is missing.", error.ToString());

            specs.Edit("models.json", models => models["models"]!.AsArray().RemoveAt(0));
            Assert.Equal(1, await RunAsync(["generate", .. options]));
            Assert.Contains("has no row in models.json", error.ToString());
        }
        finally
        {
            Directory.Delete(repository, recursive: true);
        }
    }

    [Theory]
    [InlineData]
    [InlineData("verify")]
    [InlineData("check", "now")]
    [InlineData("check", "--spec", "x")]
    [InlineData("check", "--specs")]
    [InlineData("check", "--image", "x")]
    [InlineData("generate", "models")]
    [InlineData("check", "--repository", "x")]
    [InlineData("refresh")]
    [InlineData("refresh", "control-plan")]
    [InlineData("refresh", "pdp-cloud", "--image", "permitio/pdp-v2:1.0.0")]
    [InlineData("compare", "control-plane")]
    public async Task WrongArgumentsShowTheUsage(params string[] args)
    {
        Assert.Equal(2, await RunAsync(args));
        Assert.Contains("Usage:", error.ToString());
    }

    [Theory]
    [InlineData("permitio/pdp-v2:latest")]
    [InlineData("example/pdp-v2:1.0.0@sha256:DIGEST")]
    [InlineData("--privileged")]
    public async Task RefreshRunsOnlyAPinnedPdpImage(string image)
    {
        var full = image.Replace("DIGEST", new string('a', 64));
        Assert.Equal(
            2,
            await RunAsync("refresh", "pdp-container", "--specs", specs.Path, "--image", full)
        );
        Assert.Contains("permitio/pdp-v2:TAG@sha256:DIGEST", error.ToString());
    }

    [Fact]
    public async Task AFileThatCannotBeReadIsNamed()
    {
        File.WriteAllText(specs.FileOf("operations.json"), "{");
        Assert.Equal(2, await RunAsync("check", "--specs", specs.Path));
        Assert.Contains("operations.json is not a JSON object", error.ToString());
        Assert.Equal(2, await RunAsync("check", "--specs", specs.FileOf("missing")));
        Assert.Contains("missing", error.ToString());
    }
}
