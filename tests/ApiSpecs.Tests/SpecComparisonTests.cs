using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Xunit;

namespace ApiSpecs.Tests;

public sealed class SpecComparisonTests : IAsyncLifetime
{
    private const string Spec = """
        {"openapi": "3.1.0",
         "info": {"title": "API", "version": "1"},
         "paths": {
          "/users": {"get": {"operationId": "list_users"},
                     "post": {"operationId": "create_user"}},
          "/roles": {"get": {"operationId": "list_roles"}}},
         "components": {"schemas": {
          "User": {"type": "object", "example": {"id": "1"}},
          "Role": {"type": "object"}}}}
        """;

    private static readonly string PinnedDigest = "sha256:" + new string('a', 64);
    private static readonly string NewDigest = "sha256:" + new string('b', 64);

    private readonly string directory = Directory.CreateTempSubdirectory("specs-").FullName;
    private readonly Dictionary<string, string?> replies = [];
    private readonly WebApplication server;

    public SpecComparisonTests()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        server = builder.Build();
        server.Urls.Add("http://127.0.0.1:0");
        server.Run(async context =>
        {
            var path = context.Request.Path.Value!;
            if (path == "/moved")
            {
                context.Response.Redirect("/" + PinnedSpecs.PdpCloud);
            }
            else if (replies[path] is { } reply)
            {
                await context.Response.WriteAsync(reply, context.RequestAborted);
            }
            else
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            }
        });
    }

    public async ValueTask InitializeAsync()
    {
        await server.StartAsync(TestContext.Current.CancellationToken);
        var pinned = SpecNormalizer.Normalize(JsonText.Parse(Spec));
        var sources = new JsonObject();
        foreach (var name in PinnedSpecs.Names)
        {
            File.WriteAllText(PinnedSpecs.FileOf(directory, name), pinned);
            replies[$"/{name}"] = Spec;
            sources[name] =
                name == PinnedSpecs.PdpContainer
                    ? new JsonObject { ["image"] = $"permitio/pdp-v2:1.0.0@{PinnedDigest}" }
                    : new JsonObject { ["url"] = Url(name).ToString() };
        }
        File.WriteAllText(PinnedSpecs.SourcesFile(directory), JsonText.Write(sources));
        ServeLatest(PinnedDigest);
    }

    public async ValueTask DisposeAsync()
    {
        await server.DisposeAsync();
        Directory.Delete(directory, recursive: true);
    }

    private Uri Url(string path) => new($"{server.Urls.Single()}/{path}");

    private void ServeLatest(string digest) =>
        replies["/tags"] = $$"""
            {"results": [{"name": "latest", "digest": "{{digest}}"},
                         {"name": "1.1.0", "digest": "{{NewDigest}}"},
                         {"name": "1.0.0", "digest": "{{PinnedDigest}}"}]}
            """;

    private async Task<Dictionary<string, SpecResult>> CompareAsync()
    {
        using var http = SpecRefresh.CreateClient();
        var results = await SpecComparison.RunAsync(
            directory,
            http,
            Url("tags"),
            TestContext.Current.CancellationToken
        );
        Assert.Equal(PinnedSpecs.Names, results.Select(result => result.Spec));
        return results.ToDictionary(result => result.Spec);
    }

    private void Serve(string name, string old, string replacement)
    {
        Assert.Contains(old, Spec);
        replies[$"/{name}"] = Spec.Replace(old, replacement);
    }

    [Fact]
    public async Task ANewExampleIsNoDifference()
    {
        Serve(PinnedSpecs.ControlPlane, "\"id\": \"1\"", "\"id\": \"2\"");
        Assert.All((await CompareAsync()).Values, result => Assert.Equal("same", result.State));
    }

    [Fact]
    public async Task NamesWhatChangedInASpec()
    {
        Serve(PinnedSpecs.ControlPlane, "\"/roles\"", "\"/groups\"");
        replies["/control-plane"] = replies["/control-plane"]!
            .Replace("create_user", "add_user")
            .Replace("\"Role\": {\"type\": \"object\"}", "\"Role\": {\"type\": \"string\"}");
        var results = await CompareAsync();
        var changed = results[PinnedSpecs.ControlPlane];
        Assert.Equal("changed", changed.State);
        Assert.Equal(
            "1 operation added, 1 operation removed, 1 operation changed, 1 schema changed",
            changed.Summary
        );
        Assert.Equal(
            [
                "operation added: GET /groups",
                "operation removed: GET /roles",
                "operation changed: POST /users",
                "schema changed: Role",
            ],
            changed.Details
        );
        Assert.Equal("same", results[PinnedSpecs.PdpCloud].State);
    }

    [Fact]
    public async Task FindsAChangeOutsideOperationsAndSchemas()
    {
        Serve(PinnedSpecs.PdpCloud, "\"version\": \"1\"", "\"version\": \"2\"");
        var result = (await CompareAsync())[PinnedSpecs.PdpCloud];
        Assert.Equal(("changed", "other parts changed"), (result.State, result.Summary));
    }

    [Fact]
    public async Task NamesTheNewestPdpImage()
    {
        ServeLatest(NewDigest);
        var result = (await CompareAsync())[PinnedSpecs.PdpContainer];
        Assert.Equal(
            ("changed", "pinned 1.0.0, and latest is 1.1.0"),
            (result.State, result.Summary)
        );
        Assert.Equal([$"latest: permitio/pdp-v2@{NewDigest}"], result.Details);
    }

    [Theory]
    [InlineData(null, "answered 503")]
    [InlineData("{}", null)]
    [InlineData("not JSON", null)]
    [InlineData("[]", null)]
    public async Task ASpecThatCannotBeReadLeavesTheOthersCompared(string? reply, string? reason)
    {
        Serve(PinnedSpecs.ControlPlane, "list_roles", "all_roles");
        replies["/pdp-cloud"] = reply;
        replies["/tags"] = reply;
        var results = await CompareAsync();
        Assert.Equal("changed", results[PinnedSpecs.ControlPlane].State);
        Assert.Equal("unknown", results[PinnedSpecs.PdpCloud].State);
        Assert.Equal("unknown", results[PinnedSpecs.PdpContainer].State);
        Assert.Contains(reason ?? "", results[PinnedSpecs.PdpCloud].Summary);
    }

    [Fact]
    public async Task ARedirectIsNotFollowed()
    {
        File.WriteAllText(
            PinnedSpecs.SourcesFile(directory),
            File.ReadAllText(PinnedSpecs.SourcesFile(directory)).Replace("/pdp-cloud", "/moved")
        );
        var result = (await CompareAsync())[PinnedSpecs.PdpCloud];
        Assert.Equal("unknown", result.State);
        Assert.Contains("answered 302", result.Summary);
    }

    [Fact]
    public async Task RefusesADigestOfAnotherForm()
    {
        ServeLatest("latest");
        Assert.Equal("unknown", (await CompareAsync())[PinnedSpecs.PdpContainer].State);
    }

    [Fact]
    public async Task ChangesNoPinnedFile()
    {
        var before = Directory.EnumerateFiles(directory).ToDictionary(f => f, File.ReadAllText);
        Serve(PinnedSpecs.ControlPlane, "/roles", "/groups");
        ServeLatest(NewDigest);
        await CompareAsync();
        var after = Directory.EnumerateFiles(directory).ToDictionary(f => f, File.ReadAllText);
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task WritesOneLineForTheMessageAndASummaryWithTheDetails()
    {
        Serve(PinnedSpecs.ControlPlane, "/roles", """/gr`oups\n# title""");
        var results = (await CompareAsync()).Values.ToList();
        var output = SpecComparison.Output(results);
        Assert.StartsWith("""report={"result":"found",""", output);
        Assert.Equal(output.Length - 1, output.IndexOf('\n'));
        var summary = SpecComparison.Summary(results);
        Assert.Contains("- `operation added: GET /gr'oups # title`\n", summary);
        Assert.Contains("**pdp-cloud**: same as pinned\n", summary);
    }

    [Fact]
    public void TheReportForTheMessageHasWhatChangedAndWhatWasNotCompared()
    {
        var same = new SpecResult("control-plane", "same", "", []);
        var changed = new SpecResult("pdp-cloud", "changed", "1 schema added", ["not in it"]);
        var unknown = new SpecResult("pdp-container", "unknown", "It answered\n503.", []);
        AssertReport("""{"result": "passed", "reason": "", "lines": []}""", same);
        AssertReport(
            """
            {"result": "found", "reason": "pdp-container was not compared: It answered 503.",
             "lines": ["`pdp-cloud`: 1 schema added"]}
            """,
            same,
            changed,
            unknown
        );
        AssertReport(
            """
            {"result": "unknown", "reason": "pdp-container was not compared: It answered 503.",
             "lines": []}
            """,
            same,
            unknown
        );
    }

    private static void AssertReport(string expected, params SpecResult[] results)
    {
        var output = SpecComparison.Output(results);
        Assert.StartsWith("report=", output);
        var report = JsonNode.Parse(output["report=".Length..]);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), report), output);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public async Task TheCommandFailsOnlyIfItCouldNotCompare(bool served, int expected)
    {
        Serve(PinnedSpecs.ControlPlane, "/roles", "/groups");
        replies["/pdp-cloud"] = served ? Spec : null;
        var output = Path.Combine(directory, "output");
        var summary = Path.Combine(directory, "summary");
        File.WriteAllText(output, "earlier=1\n");
        using var log = new StringWriter();
        var code = await new Commands(log, log, Url("tags")).RunAsync(
            ["compare", "--specs", directory, "--output", output, "--summary", summary],
            TestContext.Current.CancellationToken
        );
        Assert.Equal(expected, code);
        Assert.StartsWith("earlier=1\nreport={", File.ReadAllText(output));
        Assert.Contains("operation added: GET /groups", File.ReadAllText(summary));
        Assert.Contains("operation added: GET /groups", log.ToString());
    }
}
