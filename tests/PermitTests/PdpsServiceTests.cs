using System.Text.Json;
using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class PdpsServiceTests
{
    private const string Configs = "/v2/pdps/p/e/configs";
    private const string Refreshed = """{"update_id": "u1", "pdp_ids": ["c1", "c2"]}""";

    /// <summary>With the credentials that the API sends too.</summary>
    private const string Config = """
        {"id": "c1", "name": "main", "organization_id": "o", "project_id": "p",
         "environment_id": "e", "num_shards": 2, "client_secret": "canary-key",
         "opal_server_access_token": "canary-token"}
        """;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_without_credentials()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Config}]"));
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 2, PerPage = 1 };
        var page = await permit.Pdps.ListAsync(options, Stop);
        var config = Assert.Single(page.Items);
        Assert.Equal(("c1", "main", 2L), (config.Id, config.Name, config.NumShards));
        Assert.Equal((2, null), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Configs}?page=2&per_page=1 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
        Assert.All([$"{config}", JsonSerializer.Serialize(page)], text =>
            Assert.DoesNotContain("canary", text, StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task Reads_all_pages()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Config}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var configs = await permit.Pdps.ListAllAsync(null, Stop).ToListAsync(Stop);
        Assert.Equal("c1", Assert.Single(configs).Id);
        Assert.Equal(
            [
                $"GET {Configs}?page=1&per_page=100 HTTP/1.1",
                $"GET {Configs}?page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refreshes_all_pdps()
    {
        var refresh = new PdpDataRefreshRequest { Reason = "import" };
        var request = await SentAsync(pdps => pdps.RefreshAllAsync(refresh, Stop));
        Assert.Equal($"POST {Configs}/refresh HTTP/1.1", request.Line);
        Assert.Equal("""{"reason":"import"}""", request.Body);
    }

    /// <summary>The first shard has the number 0, which is not the same as no shard.</summary>
    [Theory]
    [InlineData(0L, """{"shard_id":0}""")]
    [InlineData(null, "{}")]
    public async Task Refreshes_one_pdp(long? shard, string body)
    {
        var refresh = new PdpDataRefreshRequest { ShardId = shard };
        var request = await SentAsync(pdps => pdps.RefreshAsync("a b", refresh, Stop));
        Assert.Equal($"POST {Configs}/a%20b/refresh HTTP/1.1", request.Line);
        Assert.Equal(body, request.Body);
    }

    private static async Task<RawServer.Request> SentAsync(
        Func<PdpsService, Task<PdpDataRefreshResponse>> call
    )
    {
        using var server = new RawServer(RawServer.Status(200, Refreshed));
        using var permit = Calls.ClientOf(server);
        var refresh = await call(permit.Pdps);
        Assert.Equal("u1", refresh.UpdateId);
        Assert.Equal(["c1", "c2"], refresh.PdpIds);
        return Assert.Single(server.Requests);
    }
}
