using System.Text.Json.Nodes;
using Xunit;

namespace ApiSpecs.Tests;

public class BehaviourTests
{
    private const string Nullable = """{"anyOf": [{"type": "string"}, {"type": "null"}]}""";

    private static readonly JsonObject Spec = JsonText.Parse(
        """
        {"paths": {
          "/v2/a": {"patch": {"requestBody": {"$ref": "#/components/schemas/Outer"}}},
          "/v2/b": {"post": {"requestBody": {"$ref": "#/components/schemas/Unused"}}}},
         "components": {"schemas": {
          "Outer": {"properties": {
            "name": NULLABLE, "key": {"type": "string"},
            "inner": {"type": "array", "items": {"$ref": "#/components/schemas/Inner"}},
            "v1compat_x": {"hidden_from_schema": true, "anyOf": [{"type": "null"}]}}},
          "Inner": {"properties": {
            "note": NULLABLE, "outer": {"$ref": "#/components/schemas/Outer"} } },
          "Unused": {"properties": {"x": NULLABLE } } } } }
        """.Replace("NULLABLE", Nullable)
    );

    private readonly JsonObject behaviour = JsonText.Parse(
        """
        {"sources": {
           "stack": {"how": "measured", "what": "A local API", "date": "2026-12-22"},
           "code": {"how": "read", "what": "The source of the API", "date": "2026-12-16"}},
         "facts": [
           {"id": "one", "finding": "It does.", "sources": ["stack"]},
           {"id": "two", "finding": "It may.", "sources": ["code"],
            "liveCheck": "Send it.", "correction": "fix"}],
         "nulls": [
           {"field": "Inner.note", "null": "ignored", "source": "code"},
           {"field": "Outer.name", "null": "clears", "source": "stack"}]}
        """
    );

    private List<string> Check() => Behaviour.Check(behaviour, Spec, ["PATCH /v2/a"], ["fix"]);

    private void AssertOnlyProblem(string expected) =>
        Assert.Contains(expected, Assert.Single(Check()));

    private JsonObject Item(string list, int index) => behaviour[list]![index]!.AsObject();

    private static void Set(JsonObject json, string key, string? value)
    {
        json.Remove(key);
        if (value is not null)
        {
            json.Add(key, value);
        }
    }

    [Fact]
    public void AcceptsACompleteRecord() => Assert.Empty(Check());

    [Fact]
    public void AsksForAnUndecidedNullableFieldOfARequest()
    {
        behaviour["nulls"]!.AsArray().RemoveAt(0);
        AssertOnlyProblem("Inner.note is nullable in a request. Record what null does.");
    }

    [Fact]
    public void ReportsANullRowThatNoRequestHas()
    {
        var row = Item("nulls", 1).DeepClone().AsObject();
        Set(row, "field", "Unused.x");
        behaviour["nulls"]!.AsArray().Add((JsonNode)row);
        AssertOnlyProblem("Unused.x is not a nullable field of a request.");
    }

    [Theory]
    [InlineData("nulls", "Inner.note is listed twice.")]
    [InlineData("facts", "Fact one is listed twice.")]
    public void ReportsARepeatedRow(string list, string expected)
    {
        behaviour[list]!.AsArray().Add(Item(list, 0).DeepClone());
        AssertOnlyProblem(expected);
    }

    [Theory]
    [InlineData("null", "erased", "null must be clears, ignored or rejected")]
    [InlineData("source", "memory", "unknown source memory")]
    [InlineData("color", "red", "must have exactly the keys")]
    public void ReportsAWrongNullRow(string key, string value, string expected)
    {
        Set(Item("nulls", 0), key, value);
        AssertOnlyProblem(expected);
    }

    [Theory]
    [InlineData("liveCheck", null, "no measurement supports it. Say what to check live.")]
    [InlineData("correction", "other", "unknown correction other")]
    [InlineData("finding", "", "needs an id and a finding")]
    [InlineData("color", "red", "unknown key color")]
    public void ReportsAWrongFact(string key, string? value, string expected)
    {
        Set(Item("facts", 1), key, value);
        AssertOnlyProblem(expected);
    }

    [Theory]
    [InlineData("""["stack", "memory"]""", "unknown source memory")]
    [InlineData("[]", "needs a source")]
    public void ReportsAFactWithoutAKnownSource(string sources, string expected)
    {
        Item("facts", 0)["sources"] = JsonNode.Parse(sources);
        AssertOnlyProblem(expected);
    }

    [Theory]
    [InlineData("date", "yesterday", "date must be a day")]
    [InlineData("what", "", "needs what it is")]
    [InlineData("color", "red", "must have exactly the keys")]
    public void ReportsAWrongSource(string key, string value, string expected)
    {
        Set(behaviour["sources"]!["stack"]!.AsObject(), key, value);
        AssertOnlyProblem(expected);
    }

    [Fact]
    public void ReportsASourceThatWasGuessed()
    {
        behaviour["sources"]!["code"]!["how"] = "guessed";
        AssertOnlyProblem("how must be measured, reported or read");
    }
}
