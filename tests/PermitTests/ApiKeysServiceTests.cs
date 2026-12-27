using System.Text.Json;
using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ApiKeysServiceTests
{
    private const string Listed = """
        {"id": "k1", "organization_id": "o", "object_type": "env", "access_level": "admin",
         "owner_type": "member", "created_at": "2026-01-01T00:00:00Z"}
        """;
    private const string Key = """
        {"id": "k1", "organization_id": "o", "object_type": "env", "access_level": "admin",
         "owner_type": "member", "created_at": "2026-01-01T00:00:00Z", "secret": "canary-new"}
        """;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_without_secrets()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Listed}],\"total_count\":7}}")
        );
        using var permit = ClientOf(server);
        var options = new ApiKeyListOptions
        {
            ObjectType = ApiKeyObjectType.Env,
            ProjectId = "a b",
            Page = 2,
            PerPage = 1,
        };
        var page = await permit.ApiKeys.ListAsync(options, Stop);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        var key = Assert.Single(page.Items);
        Assert.Equal(("k1", null), (key.Id, key.Secret));
        Assert.Equal(
            "GET /v2/api-key?object_type=env&proj_id=a%20b&page=2&per_page=1 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Listed}]}}"),
            RawServer.Status(200, """{"data": []}""")
        );
        using var permit = ClientOf(server);
        var options = new ApiKeyListOptions { ProjectId = "p1" };
        var keys = await permit.ApiKeys.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal("k1", Assert.Single(keys).Id);
        Assert.Equal(
            [
                "GET /v2/api-key?proj_id=p1&page=1&per_page=100 HTTP/1.1",
                "GET /v2/api-key?proj_id=p1&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Creates_a_key()
    {
        var create = new ApiKeyCreate
        {
            OrganizationId = "o",
            ObjectType = ApiKeyObjectType.Org,
            AccessLevel = MemberAccessLevel.Read,
        };
        var request = await SentAsync(keys => keys.CreateAsync(create, Stop));
        Assert.Equal("POST /v2/api-key HTTP/1.1", request.Line);
        Assert.Equal(
            """{"access_level":"read","object_type":"org","organization_id":"o"}""",
            request.Body
        );
    }

    [Fact]
    public async Task Reads_a_key()
    {
        var request = await SentAsync(keys => keys.GetAsync("a b", Stop));
        Assert.Equal("GET /v2/api-key/a%20b HTTP/1.1", request.Line);
    }

    /// <summary>
    /// The project and the environment are arguments, not the scope of the client.
    /// </summary>
    [Fact]
    public async Task Reads_the_key_of_an_environment()
    {
        var request = await SentAsync(keys => keys.GetEnvironmentKeyAsync("my p", "my e", Stop));
        Assert.Equal("GET /v2/api-key/my%20p/my%20e HTTP/1.1", request.Line);
    }

    [Fact]
    public async Task Rotates_a_secret()
    {
        var request = await SentAsync(keys => keys.RotateSecretAsync("a b", Stop));
        Assert.Equal("POST /v2/api-key/a%20b/rotate-secret HTTP/1.1", request.Line);
        Assert.Equal("", request.Body);
    }

    [Fact]
    public async Task Deletes_a_key()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = ClientOf(server);
        await permit.ApiKeys.DeleteAsync("a b", Stop);
        Assert.Equal("DELETE /v2/api-key/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Theory]
    [InlineData(409)]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(502)]
    [InlineData(503)]
    [InlineData(504)]
    public async Task Sends_a_rotation_once_whatever_the_status(int status)
    {
        using var server = new RawServer(RawServer.Status(status, "{}", "Retry-After: 0"));
        using var permit = ClientOf(server);
        var error = await Assert.ThrowsAnyAsync<PermitApiException>(() =>
            permit.ApiKeys.RotateSecretAsync("k1", Stop)
        );
        Assert.Equal(status, error.StatusCode);
        Assert.Single(server.Requests);
    }

    /// <summary>
    /// .NET can repeat a request by itself, on a new connection and on one that it used before.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sends_a_rotation_once_if_the_connection_ends(bool isUsed)
    {
        using var server = new RawServer(
            isUsed ? RawServer.Status(200, Key) : RawServer.Close,
            RawServer.Close
        );
        using var permit = ClientOf(server);
        if (isUsed)
        {
            await permit.ApiKeys.GetAsync("k1", Stop);
        }
        await Assert.ThrowsAsync<PermitConnectionException>(() =>
            permit.ApiKeys.RotateSecretAsync("k1", Stop)
        );
        Assert.Equal(1, server.Connections);
        Assert.Single(server.Requests, request =>
            request.Line.Contains("rotate-secret", StringComparison.Ordinal)
        );
    }

    /// <summary>
    /// The reply is a key, a reply that nobody can read, or an error with the key.
    /// </summary>
    [Theory]
    [InlineData(200, Key)]
    [InlineData(200, """{"secret": "canary-new", "id": 1}""")]
    [InlineData(200, """{"secret": {"canary-new": 1}}""")]
    [InlineData(200, "canary-new")]
    [InlineData(
        500,
        """{"message": "permit_key_canary", "additional_info": "permit_key_canary"}"""
    )]
    public async Task Shows_no_secret_in_a_text(int status, string reply)
    {
        using var logs = new Logs();
        using var server = new RawServer(RawServer.Status(status, reply));
        using var permit = ClientOf(server, logs);
        List<string> texts = [];
        try
        {
            var key = await permit.ApiKeys.RotateSecretAsync("k1", Stop);
            texts.AddRange($"{key}", $"{key.Secret}", JsonSerializer.Serialize(key));
        }
        catch (PermitException e)
        {
            texts.AddRange($"{e}", $"{(e as PermitApiException)?.AdditionalInfo}");
        }
        Assert.NotEmpty(logs.Lines);
        Assert.All(texts.Concat(logs.Lines), text =>
            Assert.DoesNotContain("canary", text, StringComparison.Ordinal)
        );
    }

    /// <summary>
    /// Returns the one request of a call, which returns a key with its secret. The client has no
    /// scope, so the call did not ask for one.
    /// </summary>
    private static async Task<RawServer.Request> SentAsync(
        Func<ApiKeysService, Task<ApiKeyRead>> call
    )
    {
        using var server = new RawServer(RawServer.Status(200, Key));
        using var permit = ClientOf(server);
        var key = await call(permit.ApiKeys);
        Assert.Equal(("k1", "canary-new"), (key.Id, key.Secret?.Reveal()));
        return Assert.Single(server.Requests);
    }

    private static Permit ClientOf(RawServer server, Logs? logs = null) =>
        Calls.ClientOf(
            server,
            options => (options.Project, options.Environment) = (null, null),
            logs
        );
}
