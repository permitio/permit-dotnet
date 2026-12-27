using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class UserAttributesServiceTests
{
    private const string Attributes = "/v2/schema/p/e/users/attributes";

    private static readonly string Attribute = Calls.SampleOf("ResourceAttributeRead");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Attribute}]"));
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 2, PerPage = 5 };
        var page = await permit.UserAttributes.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, null), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Attributes}?page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Attribute},{Attribute}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 3, PerPage = 2 };
        var attributes = await permit.UserAttributes.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, attributes.Count);
        Assert.Equal(
            [
                $"GET {Attributes}?page=3&per_page=2 HTTP/1.1",
                $"GET {Attributes}?page=4&per_page=2 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Attribute));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("attribute", () =>
            permit.UserAttributes.CreateAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("update", () =>
            permit.UserAttributes.UpdateAsync("level", null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Creates_an_attribute()
    {
        using var server = new RawServer(RawServer.Status(200, Attribute));
        using var permit = Calls.ClientOf(server);
        var attribute = await permit.UserAttributes.CreateAsync(
            new ResourceAttributeCreate { Key = "level", Type = AttributeType.Number },
            Stop
        );
        Assert.Equal("text", attribute.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Attributes} HTTP/1.1", request.Line);
        Assert.Equal("""{"key":"level","type":"number"}""", request.Body);
    }

    [Fact]
    public async Task Reads_an_attribute()
    {
        using var server = new RawServer(RawServer.Status(200, Attribute));
        using var permit = Calls.ClientOf(server);
        var attribute = await permit.UserAttributes.GetAsync("a b", Stop);
        Assert.Equal("text", attribute.Key);
        Assert.Equal($"GET {Attributes}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_an_attribute()
    {
        using var server = new RawServer(RawServer.Status(200, Attribute));
        using var permit = Calls.ClientOf(server);
        var update = new ResourceAttributeUpdate
        {
            Type = AttributeType.String,
            ClearDescription = true,
        };
        var attribute = await permit.UserAttributes.UpdateAsync("a b", update, Stop);
        Assert.Equal("text", attribute.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Attributes}/a%20b HTTP/1.1", request.Line);
        Assert.Equal("""{"description":null,"type":"string"}""", request.Body);
    }

    [Fact]
    public async Task Deletes_an_attribute()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.UserAttributes.DeleteAsync("a b", Stop);
        Assert.Equal($"DELETE {Attributes}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }
}
