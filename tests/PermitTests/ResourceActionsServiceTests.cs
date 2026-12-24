using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ResourceActionsServiceTests
{
    private const string Actions = "/v2/schema/p/e/resources/my%20doc/actions";

    private static readonly string Action = Calls.SampleOf("ResourceActionRead");

    private static readonly ResourceActionListOptions Billing = new()
    {
        Attributes = new Dictionary<string, object?> { ["owner"] = "billing" },
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Action}]"));
        using var permit = Calls.ClientOf(server);
        var options = Billing with { Page = 2, PerPage = 5 };
        var page = await permit.ResourceActions.ListAsync("my doc", options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, null), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Actions}?attr_owner=billing&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Action},{Action}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var actions = await permit
            .ResourceActions.ListAllAsync("my doc", Billing, Stop)
            .ToListAsync(Stop);
        Assert.Equal(2, actions.Count);
        Assert.Equal(
            [
                $"GET {Actions}?attr_owner=billing&page=1&per_page=100 HTTP/1.1",
                $"GET {Actions}?attr_owner=billing&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Creates_an_action()
    {
        using var server = new RawServer(RawServer.Status(200, Action));
        using var permit = Calls.ClientOf(server);
        var action = await permit.ResourceActions.CreateAsync(
            "my doc",
            new ResourceActionCreate { Key = "read", Name = "Read" },
            Stop
        );
        Assert.Equal("text", action.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Actions} HTTP/1.1", request.Line);
        Assert.Equal("{\"key\":\"read\",\"name\":\"Read\"}", request.Body);
    }

    [Fact]
    public async Task Reads_an_action()
    {
        using var server = new RawServer(RawServer.Status(200, Action));
        using var permit = Calls.ClientOf(server);
        var action = await permit.ResourceActions.GetAsync("my doc", "read", Stop);
        Assert.Equal("text", action.Key);
        Assert.Equal($"GET {Actions}/read HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_an_action()
    {
        using var server = new RawServer(RawServer.Status(200, Action));
        using var permit = Calls.ClientOf(server);
        var update = new ResourceActionUpdate { Name = "View", ClearDescription = true };
        var action = await permit.ResourceActions.UpdateAsync("my doc", "read", update, Stop);
        Assert.Equal("text", action.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Actions}/read HTTP/1.1", request.Line);
        Assert.Equal("{\"description\":null,\"name\":\"View\"}", request.Body);
    }

    [Fact]
    public async Task Deletes_an_action()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.ResourceActions.DeleteAsync("my doc", "read", Stop);
        Assert.Equal($"DELETE {Actions}/read HTTP/1.1", Assert.Single(server.Requests).Line);
    }
}
