using System.Text.Json.Nodes;
using Xunit;

namespace ApiSpecs.Tests;

public class ContractTests
{
    private const string One = """{"$ref": "#/components/schemas/User"}""";
    private const string List = """{"$ref": "#/components/schemas/Users"}""";
    private const string Page = """{"$ref": "#/components/schemas/UserPage"}""";

    private static readonly JsonObject Spec = JsonText.Parse(
        """
        {"components": {"schemas": {
          "User": {"type": "object", "properties": {"data": {}}},
          "Users": {"type": "array", "items": {"$ref": "#/components/schemas/User"}},
          "UserPage": {"type": "object",
            "properties": {"data": {}, "total_count": {}, "page_count": {}}}
        }}}
        """
    );

    private static Contract ContractOf(params string[] definitions)
    {
        var contract = new Contract();
        foreach (var definition in definitions)
        {
            contract.Add(JsonText.Parse(definition), Spec);
        }
        return contract;
    }

    private static string Reply(string schema, string others = "") => $$"""
        {"responses": {
          "200": {"content": {"application/json": {"schema": {{schema}} } } }{{others}} } }
        """;

    [Theory]
    [InlineData(One, "one")]
    [InlineData($$"""{"type": "object", "additionalProperties": {{One}}}""", "one")]
    [InlineData($$"""{"type": "array", "items": {{One}}}""", "list")]
    [InlineData(List, "list")]
    [InlineData(Page, "page")]
    [InlineData("""{"type": "object", "properties": {"data": {}, "total_count": {}}}""", "one")]
    [InlineData($$"""{"anyOf": [{"type": "array"}, {{Page}}]}""", "page")]
    [InlineData($$"""{"anyOf": [{{One}}, {"type": "array"}]}""", "list or one")]
    [InlineData($$"""{"anyOf": [{{One}}, {"type": "null"}]}""", "null or one")]
    [InlineData("""{"title": "Any"}""", null)]
    public void NamesTheFormOfAReply(string schema, string? expected) =>
        Assert.Equal(expected, ContractOf(Reply(schema)).Reply);

    [Fact]
    public void ACallCannotCountOnABodyThatOnlySomeRepliesHave()
    {
        Assert.Equal("none", ContractOf("""{"responses": {"204": {}}}""").Reply);
        Assert.Equal("none", ContractOf(Reply(One, """, "204": {}""")).Reply);
    }

    [Fact]
    public void AnErrorReplyDoesNotCount() =>
        Assert.Equal("one", ContractOf(Reply(One, """, "401": {}""")).Reply);

    [Fact]
    public void ListsTheRequiredParametersThatThePathDoesNotShow()
    {
        const string definition = """
            {"parameters": [
              {"in": "query", "name": "tenant", "required": true},
              {"in": "header", "name": "X-Request-ID", "required": true},
              {"in": "path", "name": "user_id", "required": true},
              {"in": "query", "name": "page", "required": false},
              {"in": "query", "name": "search"}
            ]}
            """;
        Assert.Equal("header X-Request-ID, query tenant", ContractOf(definition).Requires);
        Assert.Null(ContractOf("{}").Requires);
    }

    [Fact]
    public void ListsEachParameterOutsideThePathWithItsForm()
    {
        const string definition = """
            {"parameters": [
              {"in": "query", "name": "tenant", "required": true, "schema": {"type": "string"}},
              {"in": "header", "name": "X-Request-ID"},
              {"in": "path", "name": "user_id", "schema": {"type": "string"}}
            ]}
            """;
        const string expected = "header X-Request-ID: any, query tenant: string";
        Assert.Equal(expected, ContractOf(definition).Parameters);
        Assert.Null(ContractOf("{}").Parameters);
    }

    [Fact]
    public void NamesTheBodiesOfTheRequestAndOfEachSuccessfulReply()
    {
        const string request = $$"""
            {"requestBody": {"content": {"application/json": {"schema": {{One}} } } } }
            """;
        Assert.Equal("User", ContractOf(request).Sends);
        Assert.Null(ContractOf(request).Returns);
        const string others = """
            , "202": {"content": {"text/csv": {}}}, "204": {},
            "422": {"content": {"application/json": {"schema": {"type": "string"}}}}
            """;
        Assert.Equal("User or text/csv any", ContractOf(Reply(One, others)).Returns);
        Assert.Null(ContractOf(Reply(One)).Sends);
    }

    [Fact]
    public void ReadsTheLargestPageThatTheOperationAllows()
    {
        const string definition = """
            {"parameters": [
              {"in": "query", "name": "page", "schema": {"minimum": 1, "maximum": 7}},
              {"in": "query", "name": "per_page", "schema": {"minimum": 1, "maximum": 1000.0}}
            ]}
            """;
        Assert.Equal("1000", ContractOf(definition).PageLimit);
        Assert.Null(ContractOf("{}").PageLimit);
    }

    [Fact]
    public void AnOperationWithPagesNamesTheirLimit() =>
        Assert.Throws<InvalidDataException>(() =>
            ContractOf("""{"parameters": [{"in": "query", "name": "per_page", "schema": {}}]}""")
        );

    [Fact]
    public void JoinsWhatTwoServersSay()
    {
        Assert.Equal("one", ContractOf("""{"operationId": "unlisted"}""", Reply(One)).Reply);
        Assert.Equal("list or one", ContractOf(Reply(One), Reply(List)).Reply);
    }
}
