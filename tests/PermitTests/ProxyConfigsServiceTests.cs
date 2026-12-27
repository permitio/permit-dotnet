using System.Text;
using System.Text.Json;
using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ProxyConfigsServiceTests
{
    private const string Configs = "/v2/facts/p/e/proxy_configs";
    private const string Headers = """{"x-key": "canary-header", "x-pin": "canary"}""";

    /// <summary>A secret as the API returns it, with its auth mechanism.</summary>
    public static TheoryData<string, string> Secrets =>
        new()
        {
            { "\"canary-token\"", "\"Bearer\"" },
            { "\"ann:canary:word\"", "\"Basic\"" },
            { Headers, "\"Headers\"" },
            { "\"canary\"", "\"Digest\"" },
        };

    /// <summary>A secret to send, and texts of an error that repeat it or a part of it.</summary>
    public static TheoryData<ProxyConfigSecret, string[]> Repeated =>
        new()
        {
            { ProxyConfigSecret.Bearer("canary-token"), ["canary-token"] },
            { ProxyConfigSecret.Bearer("pw7"), ["pw7"] },
            { ProxyConfigSecret.Bearer("Bearer pw7"), ["Bearer pw7", "pw7"] },
            { ProxyConfigSecret.Basic("ann", "pw7"), ["ann:pw7", "pw7", Base64("ann:pw7")] },
            { ProxyConfigSecret.Basic("ann", "p:7"), ["ann:p:7", "p:7", Base64("ann:p:7")] },
            { ProxyConfigSecret.Basic("pw7", ""), ["pw7:", "pw7", Base64("pw7:")] },
            {
                ProxyConfigSecret.Headers(
                    new Dictionary<string, string> { ["x-key"] = "pw7", ["x-old"] = "Basic cGlu" }
                ),
                ["pw7", "Basic cGlu", "cGlu"]
            },
            {
                ProxyConfigSecret.Headers(
                    new Dictionary<string, string> { ["authorization"] = "Api-Key  pw7" }
                ),
                ["Api-Key  pw7", "pw7"]
            },
        };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Config("\"canary\"")}]"));
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 2, PerPage = 1 };
        var page = await permit.ProxyConfigs.ListAsync(options, Stop);
        var config = Assert.Single(page.Items);
        Assert.Equal(("stripe", "canary"), (config.Key, config.Secret?.RevealText()));
        Assert.Equal((2, null), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Configs}?page=2&per_page=1 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Config(Headers, "\"Headers\"")}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var configs = await permit.ProxyConfigs.ListAllAsync(null, Stop).ToListAsync(Stop);
        Assert.Equal("stripe", Assert.Single(configs).Key);
        Assert.Equal(
            [
                $"GET {Configs}?page=1&per_page=100 HTTP/1.1",
                $"GET {Configs}?page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Theory]
    [MemberData(nameof(Secrets))]
    public async Task Reads_every_kind_of_secret_and_shows_none(string secret, string mechanism)
    {
        using var logs = new Logs();
        using var server = new RawServer(RawServer.Status(200, Config(secret, mechanism)));
        using var permit = ClientOf(server, logs);
        var config = await permit.ProxyConfigs.GetAsync("a b", Stop);
        Assert.Equal($"GET {Configs}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
        Assert.Equal(mechanism.Trim('"'), config.AuthMechanism?.Value);

        var sent = JsonElement.Parse(secret);
        var isText = sent.ValueKind == JsonValueKind.String;
        Assert.Equal(isText ? sent.GetString() : null, config.Secret!.RevealText());
        Assert.Equal(
            isText ? null : sent.Deserialize<Dictionary<string, string>>(),
            config.Secret.RevealHeaders()
        );
        Assert.NotEmpty(logs.Lines);
        Assert.All(
            [$"{config}", $"{config.Secret}", JsonSerializer.Serialize(config), .. logs.Lines],
            text => Assert.DoesNotContain("canary", text, StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task Reads_a_config_without_a_secret()
    {
        using var server = new RawServer(RawServer.Status(200, Config("null", "null")));
        using var permit = Calls.ClientOf(server);
        var config = await permit.ProxyConfigs.GetAsync("stripe", Stop);
        Assert.Equal((null, null), (config.Secret, config.AuthMechanism));
    }

    [Theory]
    [InlineData("""{"secret": "canary", "id": 1}""")]
    [InlineData("""{"secret": ["canary"]}""")]
    [InlineData("""{"secret": {"x-key": {"canary": 1}}}""")]
    [InlineData("canary")]
    public async Task Shows_no_secret_of_a_reply_that_it_cannot_read(string reply)
    {
        using var logs = new Logs();
        using var server = new RawServer(RawServer.Status(200, reply));
        using var permit = ClientOf(server, logs);
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.ProxyConfigs.GetAsync("stripe", Stop)
        );
        Assert.All([$"{error}", .. logs.Lines], text =>
            Assert.DoesNotContain("canary", text, StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task Creates_a_config_with_its_auth_mechanism()
    {
        var create = NewConfig(ProxyConfigSecret.Basic("ann", "synthetic")) with
        {
            MappingRules =
            [
                new MappingRule
                {
                    Url = "https://pay/{id}",
                    HttpMethod = MappingRuleHttpMethod.Post,
                    Resource = "charge",
                    Headers = new Dictionary<string, string> { ["x-mode"] = "live" },
                },
            ],
        };
        var request = await SentAsync(configs => configs.CreateAsync(create, Stop));
        Assert.Equal($"POST {Configs} HTTP/1.1", request.Line);
        Assert.Equal(
            """
            {"auth_mechanism":"Basic","key":"stripe","mapping_rules":[
            {"headers":{"x-mode":"live"},"http_method":"post","resource":"charge",
            "url":"https://pay/{id}"}],"name":"Stripe","secret":"ann:synthetic"}
            """.ReplaceLineEndings(""),
            request.Body
        );
    }

    [Fact]
    public async Task Creates_a_config_without_a_credential()
    {
        var create = NewConfig(null) with { ClearAuthMechanism = true };
        var request = await SentAsync(configs => configs.CreateAsync(create, Stop));
        Assert.Equal(
            """{"auth_mechanism":null,"key":"stripe","name":"Stripe","secret":null}""",
            request.Body
        );
    }

    /// <summary>
    /// Without an auth mechanism the API takes each text for a token. So the proxy would send a
    /// user name and a password as a token.
    /// </summary>
    [Fact]
    public async Task A_copy_of_a_text_with_a_colon_needs_the_auth_mechanism()
    {
        var read = await ReadAsync("\"ann:canary\"", "\"Basic\"");
        using var server = new RawServer(RawServer.Status(200, Config("\"ann:canary\"")));
        using var permit = Calls.ClientOf(server);
        var create = NewConfig(read.Secret);
        var error = await Assert.ThrowsAsync<ArgumentException>("proxyConfig", () =>
            permit.ProxyConfigs.CreateAsync(create, Stop)
        );
        Assert.DoesNotContain("canary", $"{error}", StringComparison.Ordinal);
        Assert.Equal(0, server.Connections);

        create = create with { AuthMechanism = read.AuthMechanism };
        await permit.ProxyConfigs.CreateAsync(create, Stop);
        Assert.Equal(
            """{"auth_mechanism":"Basic","key":"stripe","name":"Stripe","secret":"ann:canary"}""",
            Assert.Single(server.Requests).Body
        );
    }

    [Theory]
    [InlineData("\"canary\"", "\"canary\"")]
    [InlineData("""{"x-key": "a:b"}""", """{"x-key":"a:b"}""")]
    public async Task A_copy_of_another_secret_needs_no_auth_mechanism(string secret, string sent)
    {
        var read = await ReadAsync(secret, "null");
        var request = await SentAsync(configs => configs.CreateAsync(NewConfig(read.Secret), Stop));
        Assert.EndsWith($",\"secret\":{sent}}}", request.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Updates_only_what_is_set()
    {
        var update = new ProxyConfigUpdate
        {
            MappingRules =
            [
                new MappingRuleUpdate
                {
                    Url = "https://pay",
                    HttpMethod = MappingRuleHttpMethod.Get,
                    Resource = "charge",
                    ShouldDelete = true,
                },
            ],
        };
        var request = await SentAsync(configs => configs.UpdateAsync("a b", update, Stop));
        Assert.Equal($"PATCH {Configs}/a%20b HTTP/1.1", request.Line);
        Assert.Equal(
            """{"mapping_rules":[{"http_method":"get","resource":"charge","should_delete":"""
                + """true,"url":"https://pay"}]}""",
            request.Body
        );
    }

    /// <summary>The API knows the auth mechanism of a config that it has.</summary>
    [Theory]
    [InlineData("\"ann:canary\"")]
    [InlineData("\"********\"")]
    public async Task Sends_a_secret_back_as_it_was_read(string secret)
    {
        var read = await ReadAsync(secret, "\"Basic\"");
        var update = new ProxyConfigUpdate { Secret = read.Secret };
        var request = await SentAsync(configs => configs.UpdateAsync("stripe", update, Stop));
        Assert.Equal($"{{\"secret\":{secret}}}", request.Body);
    }

    [Fact]
    public async Task Removes_a_credential()
    {
        var update = new ProxyConfigUpdate { ClearSecret = true, ClearAuthMechanism = true };
        var request = await SentAsync(configs => configs.UpdateAsync("stripe", update, Stop));
        Assert.Equal("""{"auth_mechanism":null,"secret":null}""", request.Body);
    }

    [Fact]
    public async Task Deletes_a_config()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.ProxyConfigs.DeleteAsync("a b", Stop);
        Assert.Equal($"DELETE {Configs}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Config("null")));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("proxyConfig", () =>
            permit.ProxyConfigs.CreateAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("update", () =>
            permit.ProxyConfigs.UpdateAsync("stripe", null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Theory]
    [MemberData(nameof(Repeated))]
    public async Task Hides_a_secret_that_an_error_repeats(ProxyConfigSecret secret, string[] texts)
    {
        foreach (var text in texts)
        {
            var update = new ProxyConfigUpdate { Secret = secret };
            foreach (
                var error in new[]
                {
                    await ErrorAsync(text, configs => configs.CreateAsync(NewConfig(secret), Stop)),
                    await ErrorAsync(text, configs => configs.UpdateAsync("stripe", update, Stop)),
                }
            )
            {
                Assert.Equal("not [REDACTED]!", error.Detail);
                Assert.Equal("""{"input":"[REDACTED]"}""", error.AdditionalInfo?.GetRawText());
            }
        }
    }

    /// <summary>
    /// A header that a rule matches can hold a credential. Most hold ordinary text, and without
    /// that an error could not be read. Its name can be that of another field.
    /// </summary>
    [Theory]
    [InlineData("x-key", "canary-key", "canary-key", "[REDACTED]")]
    [InlineData("x-key", "Bearer canary-key", "canary-key", "[REDACTED]")]
    [InlineData("x-key", "ApiKey canary-key", "canary-key", "[REDACTED]")]
    [InlineData("url", "ApiKey canary-key", "canary-key", "[REDACTED]")]
    [InlineData("x-key", "https://a.example/canary-key", "/canary-key", "[REDACTED]")]
    [InlineData("x-key", "strict", "strict", "strict")]
    public async Task Hides_a_long_header_of_a_rule(
        string name,
        string header,
        string text,
        string shown
    )
    {
        var headers = new Dictionary<string, string> { [name] = header };
        var create = NewConfig(ProxyConfigSecret.Bearer("synthetic")) with
        {
            MappingRules =
            [
                new MappingRule
                {
                    Url = "https://pay",
                    HttpMethod = MappingRuleHttpMethod.Get,
                    Resource = "charge",
                },
                new MappingRule
                {
                    Url = "https://pay",
                    HttpMethod = MappingRuleHttpMethod.Put,
                    Resource = "charge",
                    Headers = headers,
                },
            ],
        };
        var update = new ProxyConfigUpdate
        {
            MappingRules =
            [
                new MappingRuleUpdate
                {
                    Url = "https://pay",
                    HttpMethod = MappingRuleHttpMethod.Get,
                    Resource = "charge",
                    Headers = headers,
                },
            ],
        };
        var error = await ErrorAsync(text, configs => configs.CreateAsync(create, Stop));
        Assert.Equal($"not {shown}!", error.Detail);
        error = await ErrorAsync(text, configs => configs.UpdateAsync("stripe", update, Stop));
        Assert.Equal($"not {shown}!", error.Detail);
    }

    [Theory]
    [InlineData("https://pay.example/made-up-key?token=canary")]
    [InlineData("/made-up-key?token=canary")]
    [InlineData("/made-up-key")]
    public async Task Hides_the_url_of_a_rule(string text)
    {
        const string Url = "https://pay.example/made-up-key?token=canary";
        var create = NewConfig(ProxyConfigSecret.Bearer("synthetic")) with
        {
            MappingRules =
            [
                new MappingRule
                {
                    Url = Url,
                    HttpMethod = MappingRuleHttpMethod.Get,
                    Resource = "charge",
                },
            ],
        };
        var update = new ProxyConfigUpdate
        {
            MappingRules =
            [
                new MappingRuleUpdate
                {
                    Url = Url,
                    HttpMethod = MappingRuleHttpMethod.Get,
                    Resource = "charge",
                },
            ],
        };
        Assert.Contains("Url = [REDACTED]", $"{create}", StringComparison.Ordinal);
        Assert.Contains("Url = [REDACTED]", $"{update}", StringComparison.Ordinal);
        var error = await ErrorAsync(text, configs => configs.CreateAsync(create, Stop));
        Assert.Equal("not [REDACTED]!", error.Detail);
        error = await ErrorAsync(text, configs => configs.UpdateAsync("stripe", update, Stop));
        Assert.Equal("not [REDACTED]!", error.Detail);
    }

    private static ProxyConfigCreate NewConfig(ProxyConfigSecret? secret) =>
        new()
        {
            Key = "stripe",
            Name = "Stripe",
            Secret = secret,
        };

    private static string Config(string secret, string mechanism = "\"Bearer\"") => $$"""
        {"id": "c1", "key": "stripe", "name": "Stripe", "organization_id": "o",
         "project_id": "p", "environment_id": "e", "created_at": "2026-01-01T00:00:00Z",
         "updated_at": "2026-01-01T00:00:00Z", "mapping_rules": [],
         "secret": {{secret}}, "auth_mechanism": {{mechanism}}}
        """;

    private static string Base64(string text) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

    private static Permit ClientOf(RawServer server, Logs logs) =>
        new(
            new PermitClientOptions
            {
                ApiKey = "synthetic-key",
                ApiUrl = server.Url,
                Project = "p",
                Environment = "e",
            },
            logs
        );

    private static async Task<ProxyConfigRead> ReadAsync(string secret, string mechanism)
    {
        using var server = new RawServer(RawServer.Status(200, Config(secret, mechanism)));
        using var permit = Calls.ClientOf(server);
        return await permit.ProxyConfigs.GetAsync("stripe", Stop);
    }

    /// <summary>Returns the one request of a call that returns a config.</summary>
    private static async Task<RawServer.Request> SentAsync(
        Func<ProxyConfigsService, Task<ProxyConfigRead>> call
    )
    {
        using var server = new RawServer(RawServer.Status(200, Config("\"synthetic\"")));
        using var permit = Calls.ClientOf(server);
        Assert.Equal("stripe", (await call(permit.ProxyConfigs)).Key);
        return Assert.Single(server.Requests);
    }

    /// <summary>Returns the error of a call when the API repeats a text of the request.</summary>
    private static async Task<PermitApiException> ErrorAsync(
        string text,
        Func<ProxyConfigsService, Task> call
    )
    {
        var reply = $$"""{"additional_info": {"input": "{{text}}"}, "message": "not {{text}}!"}""";
        using var server = new RawServer(RawServer.Status(400, reply));
        using var permit = Calls.ClientOf(server);
        return await Assert.ThrowsAsync<PermitApiException>(() => call(permit.ProxyConfigs));
    }
}
