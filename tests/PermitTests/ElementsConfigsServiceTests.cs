using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ElementsConfigsServiceTests
{
    private const string Configs = "/v2/elements/p/e/config";

    private static readonly string Config = Calls.SampleOf("ElementsConfigRead");

    private static readonly ElementsConfigCreate NewConfig = new()
    {
        Key = "team",
        Name = "Team",
        ElementsType = ElementsType.UserManagement,
        RolesToLevels = new Dictionary<string, IReadOnlyList<string>> { ["LEVEL_1"] = ["admin"] },
        Settings = new Dictionary<string, object?> { ["theme"] = "dark" },
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Config}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 2, PerPage = 5 };
        var page = await permit.ElementsConfigs.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Configs}?page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Config},{Config}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { PerPage = 5 };
        var configs = await permit.ElementsConfigs.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, configs.Count);
        Assert.Equal(
            [
                $"GET {Configs}?page=1&per_page=5 HTTP/1.1",
                $"GET {Configs}?page=2&per_page=5 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Creates_a_config()
    {
        using var server = new RawServer(RawServer.Status(200, Config));
        using var permit = Calls.ClientOf(server);
        var webhook = new WebhookCreateWithElements
        {
            Url = "https://hook",
            BearerToken = new Secret("synthetic"),
        };
        var config = await permit.ElementsConfigs.CreateAsync(
            NewConfig with
            {
                Webhook = webhook,
            },
            Stop
        );
        Assert.Equal("text", config.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Configs} HTTP/1.1", request.Line);
        Assert.Equal(
            """{"elements_type":"user_management","key":"team","name":"Team","roles_to_levels":"""
                + """{"LEVEL_1":["admin"]},"settings":{"theme":"dark"},"webhook":"""
                + """{"bearer_token":"synthetic","url":"https://hook"}}""",
            request.Body
        );
    }

    [Fact]
    public async Task Reads_a_config()
    {
        using var server = new RawServer(RawServer.Status(200, Config));
        using var permit = Calls.ClientOf(server);
        var config = await permit.ElementsConfigs.GetAsync("a b", Stop);
        Assert.Equal("text", config.Key);
        Assert.Equal($"GET {Configs}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_a_config()
    {
        using var server = new RawServer(RawServer.Status(200, Config));
        using var permit = Calls.ClientOf(server);
        var update = new ElementsConfigUpdate
        {
            Name = "People",
            RolesToLevels = NewConfig.RolesToLevels,
        };
        var config = await permit.ElementsConfigs.UpdateAsync("members", update, Stop);
        Assert.Equal("text", config.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Configs}/members HTTP/1.1", request.Line);
        Assert.Equal("""{"name":"People","roles_to_levels":{"LEVEL_1":["admin"]}}""", request.Body);
    }

    /// <summary>The path to delete a config differs from the path of the other calls.</summary>
    [Fact]
    public async Task Deletes_a_config()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.ElementsConfigs.DeleteAsync("members", Stop);
        Assert.Equal(
            "DELETE /v2/elements/p/e/members HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Config));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("config", () =>
            permit.ElementsConfigs.CreateAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("update", () =>
            permit.ElementsConfigs.UpdateAsync("members", null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Theory]
    [InlineData("Bearer pw7", "https://hook.example.com/canary")]
    [InlineData("canary-token", "https://hook")]
    public async Task Hides_the_webhook_that_an_error_repeats(string token, string url)
    {
        var sent = token.Split(' ')[^1];
        using var server = new RawServer(
            RawServer.Status(400, $$"""{"message": "cannot send {{sent}} to {{url}}"}""")
        );
        using var permit = Calls.ClientOf(server);
        var create = NewConfig with
        {
            Webhook = new WebhookCreateWithElements { Url = url, BearerToken = new Secret(token) },
        };
        var update = new ElementsConfigUpdate
        {
            RolesToLevels = NewConfig.RolesToLevels,
            Webhook = new WebhookUpdate { Url = url, BearerToken = new Secret(token) },
        };
        foreach (
            var call in new Func<Task>[]
            {
                () => permit.ElementsConfigs.CreateAsync(create, Stop),
                () => permit.ElementsConfigs.UpdateAsync("members", update, Stop),
            }
        )
        {
            var error = await Assert.ThrowsAsync<PermitApiException>(call);
            Assert.Equal("cannot send [REDACTED] to [REDACTED]", error.Detail);
        }
    }

    [Fact]
    public async Task Hides_a_setting_that_an_error_repeats()
    {
        using var server = new RawServer(
            RawServer.Status(400, """{"message": "cannot use canary-setting"}""")
        );
        using var permit = Calls.ClientOf(server);
        var settings = new Dictionary<string, object?> { ["smtp"] = "canary-setting" };
        var create = NewConfig with { Settings = settings };
        var update = new ElementsConfigUpdate
        {
            RolesToLevels = NewConfig.RolesToLevels,
            Settings = settings,
        };
        foreach (
            var call in new Func<Task>[]
            {
                () => permit.ElementsConfigs.CreateAsync(create, Stop),
                () => permit.ElementsConfigs.UpdateAsync("members", update, Stop),
            }
        )
        {
            var error = await Assert.ThrowsAsync<PermitApiException>(call);
            Assert.Equal("cannot use [REDACTED]", error.Detail);
        }
    }

    /// <summary>
    /// The setting <c>resource</c> is a key, and the API names it if there is no such resource.
    /// </summary>
    [Fact]
    public async Task An_error_shows_the_resource_of_the_settings()
    {
        const string Body = """
            {"message": "no document-1", "additional_info": ["document-1", "canary-1", "canary-2"]}
            """;
        using var server = new RawServer(RawServer.Status(404, Body));
        using var permit = Calls.ClientOf(server);
        var config = NewConfig with
        {
            Settings = new Dictionary<string, object?>
            {
                ["resource"] = "document-1",
                ["resources"] = "canary-1",
                ["smtp"] = new Dictionary<string, object?> { ["resource"] = "canary-2" },
            },
        };
        var error = await Assert.ThrowsAsync<PermitNotFoundException>(() =>
            permit.ElementsConfigs.CreateAsync(config, Stop)
        );
        Assert.Equal("no document-1", error.Detail);
        Assert.Equal(
            """["document-1","[REDACTED]","[REDACTED]"]""",
            error.AdditionalInfo?.GetRawText()
        );
    }

    [Theory]
    [InlineData("POST /made/up-hook-1?wait=1 gave 500", "POST [REDACTED] gave 500")]
    [InlineData("POST /made/up-hook-1 gave 500", "POST [REDACTED] gave 500")]
    [InlineData("no https://a.example:443/made/up-hook-1", "no https://a.example:443[REDACTED]")]
    [InlineData("no answer from a.example", "no answer from a.example")]
    public async Task Hides_the_path_of_the_webhook_that_an_error_repeats(
        string detail,
        string expected
    )
    {
        using var server = new RawServer(RawServer.Status(400, $$"""{"message": "{{detail}}"}"""));
        using var permit = Calls.ClientOf(server);
        var config = NewConfig with
        {
            Webhook = new() { Url = "https://a.example/made/up-hook-1?wait=1#top" },
        };
        var error = await Assert.ThrowsAsync<PermitApiException>(() =>
            permit.ElementsConfigs.CreateAsync(config, Stop)
        );
        Assert.Equal(expected, error.Detail);
    }
}
