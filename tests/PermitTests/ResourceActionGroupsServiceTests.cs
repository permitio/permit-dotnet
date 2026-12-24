using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ResourceActionGroupsServiceTests
{
    private const string Groups = "/v2/schema/p/e/resources/my%20doc/action_groups";

    private static readonly string Group = Calls.SampleOf("ResourceActionGroupRead");

    private static readonly ResourceActionGroupListOptions Billing = new()
    {
        Attributes = new Dictionary<string, object?> { ["owner"] = "billing" },
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Group}]"));
        using var permit = Calls.ClientOf(server);
        var options = Billing with { Page = 2, PerPage = 5 };
        var page = await permit.ResourceActionGroups.ListAsync("my doc", options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, null), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Groups}?attr_owner=billing&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Group},{Group}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var groups = await permit
            .ResourceActionGroups.ListAllAsync("my doc", Billing, Stop)
            .ToListAsync(Stop);
        Assert.Equal(2, groups.Count);
        Assert.Equal(
            [
                $"GET {Groups}?attr_owner=billing&page=1&per_page=100 HTTP/1.1",
                $"GET {Groups}?attr_owner=billing&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Creates_an_action_group()
    {
        using var server = new RawServer(RawServer.Status(200, Group));
        using var permit = Calls.ClientOf(server);
        var group = await permit.ResourceActionGroups.CreateAsync(
            "my doc",
            new ResourceActionGroupCreate
            {
                Key = "edit",
                Name = "Edit",
                Actions = ["read", "write"],
            },
            Stop
        );
        Assert.Equal("text", group.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Groups} HTTP/1.1", request.Line);
        Assert.Equal(
            "{\"actions\":[\"read\",\"write\"],\"key\":\"edit\",\"name\":\"Edit\"}",
            request.Body
        );
    }

    [Fact]
    public async Task Reads_an_action_group()
    {
        using var server = new RawServer(RawServer.Status(200, Group));
        using var permit = Calls.ClientOf(server);
        var group = await permit.ResourceActionGroups.GetAsync("my doc", "edit", Stop);
        Assert.Equal("text", group.Key);
        Assert.Equal($"GET {Groups}/edit HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_an_action_group()
    {
        using var server = new RawServer(RawServer.Status(200, Group));
        using var permit = Calls.ClientOf(server);
        var update = new ResourceActionGroupUpdate { Actions = [] };
        var group = await permit.ResourceActionGroups.UpdateAsync("my doc", "edit", update, Stop);
        Assert.Equal("text", group.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Groups}/edit HTTP/1.1", request.Line);
        Assert.Equal("{\"actions\":[]}", request.Body);
    }

    [Fact]
    public async Task Deletes_an_action_group()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.ResourceActionGroups.DeleteAsync("my doc", "edit", Stop);
        Assert.Equal($"DELETE {Groups}/edit HTTP/1.1", Assert.Single(server.Requests).Line);
    }
}
