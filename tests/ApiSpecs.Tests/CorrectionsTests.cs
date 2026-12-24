using System.Text.Json.Nodes;
using Xunit;

namespace ApiSpecs.Tests;

public class CorrectionsTests
{
    private const string Added = """{"path": "/new", "value": 1}""";

    private readonly JsonObject spec = JsonText.Parse(
        """{"tags": ["a", "b", "b"], "paths": {"/v2/x": {"get": 1}}}"""
    );

    private List<string> Apply(params string[] corrections)
    {
        var document = JsonText.Parse($$"""{"corrections": [{{string.Join(',', corrections)}}]}""");
        return Corrections.Apply(document, new Dictionary<string, JsonObject> { ["api"] = spec });
    }

    private static string Correction(string changes) => $$"""
        {"id": "c", "spec": "api", "ticket": "PER-1", "reason": "r", "changes": [{{changes}}]}
        """;

    [Fact]
    public void ReplacesRemovesAndAdds()
    {
        Assert.Empty(
            Apply(
                Correction(
                    """
                    {"path": "/paths/~1v2~1x/get", "expect": 1, "value": 2},
                    {"path": "/tags/2", "expect": "b"},
                    {"path": "/paths/~1y", "value": {}}
                    """
                )
            )
        );
        var expected = JsonText.Parse(
            """{"tags": ["a", "b"], "paths": {"/v2/x": {"get": 2}, "/y": {}}}"""
        );
        Assert.True(JsonNode.DeepEquals(expected, spec), spec.ToJsonString());
    }

    [Theory]
    [InlineData("""{"path": "/paths/~1v2~1x/get", "expect": 7, "value": 2}""")]
    [InlineData("""{"path": "/paths/~1v2~1x/put", "expect": 1}""")]
    [InlineData("""{"path": "/tags/3", "expect": "b"}""")]
    [InlineData("""{"path": "/paths/~1v2~1x", "value": {}}""")]
    public void ReportsAChangeThatUpstreamMadeAndLeavesTheSpecAlone(string change)
    {
        var before = spec.DeepClone();
        var problem = Assert.Single(Apply(Correction(change)));
        Assert.StartsWith("Correction c is stale.", problem);
        Assert.True(JsonNode.DeepEquals(before, spec), spec.ToJsonString());
    }

    [Theory]
    [InlineData("""{"path": "/paths/~1v2~1x/get"}""")]
    [InlineData("""{"value": 1}""")]
    [InlineData("""{"path": "/a", "value": 1, "replace": true}""")]
    [InlineData("""{"path": "/missing/a", "value": 1}""")]
    public void ReportsAMalformedChange(string change) => Assert.Single(Apply(Correction(change)));

    [Theory]
    [InlineData("\"PER-1\"", "\"none\"", "needs a reason and a PER ticket")]
    [InlineData("\"r\"", "\" \"", "needs a reason and a PER ticket")]
    [InlineData("\"changes\"", "\"change\"", "must have exactly the keys")]
    [InlineData("\"api\"", "\"apis\"", "names no pinned spec: apis")]
    public void NeedsATicketAReasonTheExactKeysAndAKnownSpec(
        string text,
        string replacement,
        string expected
    )
    {
        var problem = Assert.Single(Apply(Correction(Added).Replace(text, replacement)));
        Assert.Contains(expected, problem);
    }

    [Fact]
    public void ReportsARepeatedId()
    {
        var second = Correction(Added.Replace("/new", "/newer"));
        Assert.Equal(["Correction c is listed twice."], Apply(Correction(Added), second));
    }
}
