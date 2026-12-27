using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ResourcesServiceTests
{
    private const string Resources = "/v2/schema/p/e/resources";

    private static readonly string Resource = Calls.SampleOf("ResourceRead");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Resource}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ResourceListOptions
        {
            Page = 2,
            PerPage = 5,
            Search = "a b",
            TypeAttributes = new Dictionary<string, object?> { ["owner"] = "x&y", ["level"] = 3 },
            IncludeBuiltIn = true,
            IncludeTotalCount = true,
        };
        var page = await permit.Resources.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        const string Filters = "search=a%20b&attr_owner=x%26y&attr_level=3";
        const string Flags = "include_built_in=true&include_total_count=true";
        Assert.Equal(
            $"GET {Resources}?{Filters}&{Flags}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Resource},{Resource}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ResourceListOptions { Search = "doc" };
        var resources = await permit.Resources.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, resources.Count);
        Assert.Equal(
            [
                $"GET {Resources}?search=doc&page=1&per_page=100 HTTP/1.1",
                $"GET {Resources}?search=doc&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refuses_a_filter_without_a_value()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        ResourceListOptions[] blank =
        [
            new() { Search = " " },
            new() { TypeAttributes = new Dictionary<string, object?>() },
            new() { TypeAttributes = new Dictionary<string, object?> { ["owner"] = null } },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.Resources.ListAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Creates_a_resource()
    {
        using var server = new RawServer(RawServer.Status(200, Resource));
        using var permit = Calls.ClientOf(server);
        var resource = await permit.Resources.CreateAsync(
            new ResourceCreate
            {
                Key = "document",
                Name = "Document",
                Actions = new Dictionary<string, ActionBlockEditable>
                {
                    ["read"] = new() { Name = "Read" },
                },
                Relations = new Dictionary<string, string> { ["parent"] = "folder" },
            },
            Stop
        );
        Assert.Equal("text", resource.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Resources} HTTP/1.1", request.Line);
        const string Actions = "\"actions\":{\"read\":{\"name\":\"Read\"}}";
        const string Names = "\"key\":\"document\",\"name\":\"Document\"";
        Assert.Equal(
            $"{{{Actions},{Names},\"relations\":{{\"parent\":\"folder\"}}}}",
            request.Body
        );
    }

    [Fact]
    public async Task Reads_a_resource()
    {
        using var server = new RawServer(RawServer.Status(200, Resource));
        using var permit = Calls.ClientOf(server);
        var resource = await permit.Resources.GetAsync("a b", Stop);
        Assert.Equal("text", resource.Key);
        Assert.Equal($"GET {Resources}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Replaces_a_resource()
    {
        using var server = new RawServer(RawServer.Status(200, Resource));
        using var permit = Calls.ClientOf(server);
        var replacement = new ResourceReplace
        {
            Name = "Document",
            Actions = new Dictionary<string, ActionBlockEditable>(),
        };
        var resource = await permit.Resources.ReplaceAsync("document", replacement, Stop);
        Assert.Equal("text", resource.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PUT {Resources}/document HTTP/1.1", request.Line);
        Assert.Equal("{\"actions\":{},\"name\":\"Document\"}", request.Body);
    }

    [Fact]
    public async Task Updates_a_resource()
    {
        using var server = new RawServer(RawServer.Status(200, Resource));
        using var permit = Calls.ClientOf(server);
        var update = new ResourceUpdate { Name = "Paper", ClearDescription = true };
        var resource = await permit.Resources.UpdateAsync("document", update, Stop);
        Assert.Equal("text", resource.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Resources}/document HTTP/1.1", request.Line);
        Assert.Equal("{\"description\":null,\"name\":\"Paper\"}", request.Body);
    }

    [Fact]
    public async Task Deletes_a_resource()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.Resources.DeleteAsync("document", Stop);
        Assert.Equal($"DELETE {Resources}/document HTTP/1.1", Assert.Single(server.Requests).Line);
    }
}
