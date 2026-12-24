using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ConditionSetRulesServiceTests
{
    private const string Rules = "/v2/facts/p/e/set_rules";

    private static readonly string Rule = Calls.SampleOf("ConditionSetRuleRead");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Rule}]"));
        using var permit = Calls.ClientOf(server);
        var options = new ConditionSetRuleListOptions
        {
            Page = 2,
            PerPage = 5,
            UserSet = "a b",
            Permission = "read",
            ResourceSet = "drafts",
        };
        var page = await permit.ConditionSetRules.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal(2, page.Number);
        const string Query = "user_set=a%20b&permission=read&resource_set=drafts";
        Assert.Equal(
            $"GET {Rules}?{Query}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Rule},{Rule}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ConditionSetRuleListOptions { ResourceSet = "drafts" };
        var rules = await permit.ConditionSetRules.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, rules.Count);
        Assert.Equal(
            [
                $"GET {Rules}?resource_set=drafts&page=1&per_page=100 HTTP/1.1",
                $"GET {Rules}?resource_set=drafts&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refuses_a_blank_filter()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        ConditionSetRuleListOptions[] blank =
        [
            new() { UserSet = "" },
            new() { Permission = " " },
            new() { ResourceSet = "\t" },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.ConditionSetRules.ListAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("rule", () =>
            permit.ConditionSetRules.CreateAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("rule", () =>
            permit.ConditionSetRules.DeleteAsync(null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Creates_a_rule()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Rule}]"));
        using var permit = Calls.ClientOf(server);
        var rules = await permit.ConditionSetRules.CreateAsync(
            new ConditionSetRuleCreate
            {
                UserSet = "editor",
                Permission = "document:edit",
                ResourceSet = "drafts",
                IsRole = true,
            },
            Stop
        );
        Assert.Equal("text", Assert.Single(rules).Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Rules} HTTP/1.1", request.Line);
        Assert.Equal(
            "{\"is_role\":true,\"permission\":\"document:edit\",\"resource_set\":\"drafts\","
                + "\"user_set\":\"editor\"}",
            request.Body
        );
    }

    [Fact]
    public async Task Deletes_a_rule()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.ConditionSetRules.DeleteAsync(
            new ConditionSetRuleRemove
            {
                UserSet = "staff",
                Permission = "document:edit",
                ResourceSet = "document",
                IsResource = true,
            },
            Stop
        );
        var request = Assert.Single(server.Requests);
        Assert.Equal($"DELETE {Rules} HTTP/1.1", request.Line);
        Assert.Equal(
            "{\"is_resource\":true,\"permission\":\"document:edit\",\"resource_set\":\"document\","
                + "\"user_set\":\"staff\"}",
            request.Body
        );
    }
}
