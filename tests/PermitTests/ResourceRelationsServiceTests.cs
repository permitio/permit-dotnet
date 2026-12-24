using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ResourceRelationsServiceTests
{
    private const string Relations = "/v2/schema/p/e/resources/my%20doc/relations";

    private static readonly string Relation = Calls.SampleOf("RelationRead");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Relation}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 2, PerPage = 5 };
        var page = await permit.ResourceRelations.ListAsync("my doc", options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Relations}?page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Relation},{Relation}]}}"),
            RawServer.Status(200, "{\"data\":[]}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 3, PerPage = 2 };
        var relations = await permit
            .ResourceRelations.ListAllAsync("my doc", options, Stop)
            .ToListAsync(Stop);
        Assert.Equal(2, relations.Count);
        Assert.Equal(
            [
                $"GET {Relations}?page=3&per_page=2 HTTP/1.1",
                $"GET {Relations}?page=4&per_page=2 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Creates_a_relation()
    {
        using var server = new RawServer(RawServer.Status(200, Relation));
        using var permit = Calls.ClientOf(server);
        var relation = await permit.ResourceRelations.CreateAsync(
            "my doc",
            new RelationCreate
            {
                Key = "parent",
                Name = "Parent",
                SubjectResource = "folder",
            },
            Stop
        );
        Assert.Equal("text", relation.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Relations} HTTP/1.1", request.Line);
        Assert.Equal(
            "{\"key\":\"parent\",\"name\":\"Parent\",\"subject_resource\":\"folder\"}",
            request.Body
        );
    }

    [Fact]
    public async Task Reads_a_relation()
    {
        using var server = new RawServer(RawServer.Status(200, Relation));
        using var permit = Calls.ClientOf(server);
        var relation = await permit.ResourceRelations.GetAsync("my doc", "parent", Stop);
        Assert.Equal("text", relation.Key);
        Assert.Equal($"GET {Relations}/parent HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Deletes_a_relation()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.ResourceRelations.DeleteAsync("my doc", "parent", Stop);
        Assert.Equal($"DELETE {Relations}/parent HTTP/1.1", Assert.Single(server.Requests).Line);
    }
}
