using System.Text.Json;
using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ConditionSetsServiceTests
{
    private const string Sets = "/v2/schema/p/e/condition_sets";

    private static readonly string Set = Calls.SampleOf("ConditionSetRead");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Set}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ConditionSetListOptions
        {
            Page = 2,
            PerPage = 5,
            Search = "a b",
            Type = ConditionSetType.Userset,
            IncludeTotalCount = true,
        };
        var page = await permit.ConditionSets.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        const string Query = "search=a%20b&type=userset&include_total_count=true";
        Assert.Equal(
            $"GET {Sets}?{Query}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Set},{Set}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ConditionSetListOptions { Type = ConditionSetType.Resourceset };
        var sets = await permit.ConditionSets.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, sets.Count);
        Assert.Equal(
            [
                $"GET {Sets}?type=resourceset&page=1&per_page=100 HTTP/1.1",
                $"GET {Sets}?type=resourceset&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refuses_a_blank_filter()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        ConditionSetListOptions[] blank =
        [
            new() { Search = " " },
            new() { Type = default(ConditionSetType) },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.ConditionSets.ListAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Set));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("conditionSet", () =>
            permit.ConditionSets.CreateAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("update", () =>
            permit.ConditionSets.UpdateAsync("staff", null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Creates_a_condition_set()
    {
        using var server = new RawServer(RawServer.Status(200, Set));
        using var permit = Calls.ClientOf(server);
        var set = await permit.ConditionSets.CreateAsync(
            new ConditionSetCreate
            {
                Key = "staff",
                Name = "Staff",
                Type = ConditionSetType.Userset,
            },
            Stop
        );
        Assert.Equal("text", set.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Sets} HTTP/1.1", request.Line);
        Assert.Equal("{\"key\":\"staff\",\"name\":\"Staff\",\"type\":\"userset\"}", request.Body);
    }

    [Fact]
    public async Task Reads_a_condition_set()
    {
        using var server = new RawServer(RawServer.Status(200, Set));
        using var permit = Calls.ClientOf(server);
        var set = await permit.ConditionSets.GetAsync("a b", Stop);
        Assert.Equal("text", set.Key);
        Assert.Equal($"GET {Sets}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_a_condition_set()
    {
        using var server = new RawServer(RawServer.Status(200, Set));
        using var permit = Calls.ClientOf(server);
        var update = new ConditionSetUpdate { Name = "All staff", ClearParentId = true };
        var set = await permit.ConditionSets.UpdateAsync("staff", update, Stop);
        Assert.Equal("text", set.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Sets}/staff HTTP/1.1", request.Line);
        Assert.Equal("{\"name\":\"All staff\",\"parent_id\":null}", request.Body);
    }

    [Theory]
    [InlineData("{\"not\":{\"allOf\":[],\"allOf\":[]}}")]
    [InlineData("{\"allOf\":[{\"user.private\":{},\"user.private\":{}}]}")]
    [InlineData("{\"allOf\":[{\"user.private\":{},\"user.\\u0070rivate\":{}}]}")]
    [InlineData("{\"user.age\":{\"less-than\":1,\"less-than\":2}}")]
    public async Task Refuses_conditions_with_the_same_name_twice_in_an_object(string json)
    {
        using var server = new RawServer(RawServer.Status(200, Set));
        using var permit = Calls.ClientOf(server);
        var conditions = JsonSerializer.Deserialize<Dictionary<string, object?>>(json);
        var set = new ConditionSetCreate
        {
            Key = "a",
            Name = "a",
            Conditions = conditions,
        };
        var update = new ConditionSetUpdate { Conditions = conditions };
        Dictionary<string, Func<Task>> calls = new()
        {
            ["ConditionSetCreate"] = () => permit.ConditionSets.CreateAsync(set, Stop),
            ["ConditionSetUpdate"] = () => permit.ConditionSets.UpdateAsync("a", update, Stop),
        };
        foreach (var (model, call) in calls)
        {
            var error = await Assert.ThrowsAsync<ArgumentException>(call);
            Assert.Equal(
                $"{model}.conditions has an object with the same name twice.",
                error.Message
            );
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Sends_conditions_with_names_that_differ_only_in_their_case()
    {
        const string Json = "{\"user.Age\":{\"equals\":1},\"user.age\":{\"equals\":2}}";
        using var server = new RawServer(RawServer.Status(200, Set));
        using var permit = Calls.ClientOf(server);
        var update = new ConditionSetUpdate
        {
            Conditions = JsonSerializer.Deserialize<Dictionary<string, object?>>(Json),
        };
        await permit.ConditionSets.UpdateAsync("a", update, Stop);
        Assert.Equal($"{{\"conditions\":{Json}}}", Assert.Single(server.Requests).Body);
    }

    /// <summary>The API refuses such conditions with status 400, and not 422.</summary>
    [Fact]
    public async Task Says_why_the_api_does_not_accept_the_conditions()
    {
        const string Reason =
            "Value error, You cannot put two attribute conditions in the same object. "
            + "Use logical operators like and/or to combine several conditions!";
        const string Refusal = $$"""
            {"detail": {"errors": {
              "error-0": {"message": "{{Reason}}", "type": "value_error",
                          "location": ["conditions"]},
              "error-1": {"message": "Field required", "type": "missing",
                          "location": ["conditions", "not"]}
            } } }
            """;
        using var server = new RawServer(RawServer.Status(400, Refusal));
        using var permit = Calls.ClientOf(server);
        var refused = new ConditionSetCreate { Key = "bad", Name = "bad" };
        Func<Task>[] calls =
        [
            () => permit.ConditionSets.CreateAsync(refused, Stop),
            () => permit.ConditionSets.UpdateAsync("bad", new ConditionSetUpdate(), Stop),
        ];
        foreach (var call in calls)
        {
            var error = await Assert.ThrowsAsync<PermitApiException>(call);
            Assert.Equal(400, error.StatusCode);
            Assert.Equal($"conditions: {Reason}; conditions.not: Field required", error.Detail);
        }
    }

    [Fact]
    public async Task Deletes_a_condition_set()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.ConditionSets.DeleteAsync("staff", Stop);
        Assert.Equal($"DELETE {Sets}/staff HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Reads_the_sets_above_and_below()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Set},{Set}]"));
        using var permit = Calls.ClientOf(server);
        Assert.Equal(2, (await permit.ConditionSets.GetAncestorsAsync("staff", Stop)).Count);
        Assert.Equal(2, (await permit.ConditionSets.GetDescendantsAsync("staff", Stop)).Count);
        Assert.Equal(
            [$"GET {Sets}/staff/ancestors HTTP/1.1", $"GET {Sets}/staff/descendants HTTP/1.1"],
            server.Requests.Select(request => request.Line)
        );
    }
}
