using System.Text.Json;
using Xunit;

namespace ApiSpecs.Tests;

public class SpecNormalizerTests
{
    private static string Normalize(string json) => SpecNormalizer.Normalize(JsonText.Parse(json));

    [Fact]
    public void SortsKeysAndKeepsNumbersTextAndArrayOrder()
    {
        const string json = """
            {"c": [2, 1], "b": {"y": "<\u00e9>", "x": null}, "a": 0.0, "B": 9007199254740993}
            """;
        const string expected = """
            {
              "B": 9007199254740993,
              "a": 0.0,
              "b": {
                "x": null,
                "y": "<é>"
              },
              "c": [
                2,
                1
              ]
            }

            """;
        Assert.Equal(expected.ReplaceLineEndings("\n"), Normalize(json));
    }

    [Theory]
    [InlineData("""{"schemas": {"User": {"type": "object", "example": {"id": "ID"}}}}""")]
    [InlineData("""{"content": {"application/json": {"examples": {"a": "ID"}}}}""")]
    public void LeavesOutExamplesThatChangeWithEachServer(string spec)
    {
        Assert.Equal(Normalize(spec), Normalize(spec.Replace("ID", "other")));
        Assert.DoesNotContain("ID", Normalize(spec));
    }

    [Theory]
    [InlineData("""{"properties": {"example": {"type": "ID"}}}""")]
    [InlineData("""{"default": {"example": "ID"}}""")]
    [InlineData("""{"enum": [{"example": "ID"}]}""")]
    [InlineData("""{"description": "ID"}""")]
    public void KeepsDescriptionsAndNamesAndValuesThatAreNoExamples(string spec) =>
        Assert.Contains("ID", Normalize(spec));

    [Theory]
    [InlineData("""{"a": 1, "a": 2}""")]
    [InlineData("""{"a": 1,}""")]
    [InlineData("""{"a": 1} x""")]
    [InlineData("")]
    public void RefusesTextThatIsNotStrictJson(string text) =>
        Assert.ThrowsAny<JsonException>(() => JsonText.Parse(text));

    [Fact]
    public void RefusesJsonThatIsNoObject() =>
        Assert.Throws<InvalidDataException>(() => JsonText.Parse("[]"));
}
