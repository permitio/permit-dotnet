using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class EnvironmentsServiceTests
{
    private const string Environments = "/v2/projects/shop/envs";

    private const string Processing = """{"task_id":"task-1","status":"processing"}""";

    private static readonly string Environment = Calls.SampleOf("EnvironmentRead");

    private static readonly EnvironmentCopy IntoProduction = new()
    {
        TargetEnvironment = new EnvironmentCopyTarget { Existing = "production" },
        ConflictStrategy = EnvironmentCopyConflictStrategy.Overwrite,
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Environment}]"));
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 2, PerPage = 5 };
        var page = await permit.Environments.ListAsync("shop", options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, null), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Environments}?page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Environment},{Environment}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { PerPage = 5 };
        var environments = await permit
            .Environments.ListAllAsync("shop", options, Stop)
            .ToListAsync(Stop);
        Assert.Equal(2, environments.Count);
        Assert.Equal(
            [
                $"GET {Environments}?page=1&per_page=5 HTTP/1.1",
                $"GET {Environments}?page=2&per_page=5 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Creates_an_environment()
    {
        using var server = new RawServer(RawServer.Status(200, Environment));
        using var permit = Calls.ClientOf(server);
        var create = new EnvironmentCreate { Key = "staging", Name = "Staging" };
        var environment = await permit.Environments.CreateAsync("shop", create, Stop);
        Assert.Equal("text", environment.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Environments} HTTP/1.1", request.Line);
        Assert.Equal("""{"key":"staging","name":"Staging"}""", request.Body);
    }

    [Fact]
    public async Task Reads_an_environment()
    {
        using var server = new RawServer(RawServer.Status(200, Environment));
        using var permit = Calls.ClientOf(server);
        var environment = await permit.Environments.GetAsync("shop", "a b", Stop);
        Assert.Equal("text", environment.Key);
        Assert.Equal($"GET {Environments}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_an_environment()
    {
        using var server = new RawServer(RawServer.Status(200, Environment));
        using var permit = Calls.ClientOf(server);
        var update = new EnvironmentUpdate { Name = "Test", ClearJwks = true };
        var environment = await permit.Environments.UpdateAsync("shop", "staging", update, Stop);
        Assert.Equal("text", environment.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Environments}/staging HTTP/1.1", request.Line);
        Assert.Equal("""{"jwks":null,"name":"Test"}""", request.Body);
    }

    [Fact]
    public void The_text_of_a_jwks_has_no_key_and_no_url()
    {
        var key = new Dictionary<string, object?> { ["kty"] = "RSA", ["d"] = "canary" };
        var jwks = new JwksConfig
        {
            Jwks = new Jwks { Keys = [key] },
            Ttl = 60,
            Url = "https://login.example/keys?token=canary",
        };
        const string Text =
            "JwksConfig { Jwks = Jwks { Keys = [REDACTED] }, Ttl = 60, Url = [REDACTED] }";
        Assert.Equal(Text, $"{jwks}");
        Assert.Equal(
            $"EnvironmentUpdate {{ Jwks = {Text} }}",
            $"{new EnvironmentUpdate { Jwks = jwks }}"
        );
    }

    [Theory]
    [InlineData("canary-setting", "[REDACTED]")]
    [InlineData("canary-in-a-list", "[REDACTED]")]
    [InlineData("canary-far-inside", "[REDACTED]")]
    [InlineData("canary-key", "[REDACTED]")]
    [InlineData("https://login.example/canary-url", "[REDACTED]")]
    [InlineData("POST /canary-url", "POST [REDACTED]")]
    [InlineData("the name Environment-1 and the issuer Issuer-1", null)]
    [InlineData("a short setting: on", null)]
    public async Task Hides_a_setting_that_an_error_repeats(string text, string? shown)
    {
        object deep = "canary-far-inside";
        for (var level = 0; level < 190; level++)
        {
            deep = new[] { deep };
        }
        var settings = new Dictionary<string, object?>
        {
            ["deep"] = deep,
            ["smtp"] = new Dictionary<string, object?> { ["password"] = "canary-setting" },
            ["list"] = new object?[] { 25, null, "canary-in-a-list" },
            ["mode"] = "on",
        };
        var key = new Dictionary<string, object?> { ["d"] = "canary-key" };
        var jwks = new JwksConfig
        {
            Issuer = ["Issuer-1"],
            Jwks = new Jwks { Keys = [key] },
            Url = "https://login.example/canary-url",
        };
        var create = new EnvironmentCreate
        {
            Key = "test",
            Name = "Environment-1",
            Settings = settings,
            Jwks = jwks,
        };
        var update = new EnvironmentUpdate { Settings = settings, Jwks = jwks };
        var copy = new EnvironmentCopy
        {
            TargetEnvironment = new EnvironmentCopyTarget { NewEnvironment = create },
        };
        var project = new ProjectCreate
        {
            Key = "shop",
            Name = "Shop",
            InitialEnvironments = [create],
        };
        using var server = new RawServer(RawServer.Status(400, $$"""{"message":"{{text}}"}"""));
        using var permit = Calls.ClientOf(server);
        foreach (
            var call in new Func<Task>[]
            {
                () => permit.Environments.CreateAsync("shop", create, Stop),
                () => permit.Environments.UpdateAsync("shop", "test", update, Stop),
                () => permit.Environments.CopyAsync("shop", "dev", copy, Stop),
                () => permit.Environments.StartCopyAsync("shop", "dev", copy, default, Stop),
                () => permit.Projects.CreateAsync(project, Stop),
            }
        )
        {
            var error = await Assert.ThrowsAsync<PermitApiException>(call);
            Assert.Equal(shown ?? text, error.Detail);
        }
    }

    [Fact]
    public async Task Deletes_an_environment()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.Environments.DeleteAsync("shop", "staging", Stop);
        Assert.Equal(
            $"DELETE {Environments}/staging HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_the_statistics()
    {
        var sample = Calls.SampleOf("EnvironmentWithStatistics");
        using var server = new RawServer(RawServer.Status(200, sample));
        using var permit = Calls.ClientOf(server);
        var environment = await permit.Environments.GetStatsAsync("shop", "staging", Stop);
        Assert.Equal("text", environment.Key);
        Assert.NotEqual(0, environment.Stats.Users);
        Assert.Single(environment.PdpConfigs);
        Assert.Equal(
            $"GET {Environments}/staging/stats HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Copies_an_environment()
    {
        using var server = new RawServer(RawServer.Status(200, Environment));
        using var permit = Calls.ClientOf(server);
        var copy = new EnvironmentCopy
        {
            TargetEnvironment = new EnvironmentCopyTarget
            {
                NewEnvironment = new EnvironmentCreate { Key = "test", Name = "Test" },
            },
        };
        var target = await permit.Environments.CopyAsync("shop", "staging", copy, Stop);
        Assert.Equal("text", target.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Environments}/staging/copy HTTP/1.1", request.Line);
        Assert.Equal("""{"target_env":{"new":{"key":"test","name":"Test"}}}""", request.Body);
    }

    [Fact]
    public async Task Follows_a_copy_to_its_end()
    {
        using var server = new RawServer(
            RawServer.Status(202, Processing),
            RawServer.Status(200, Processing),
            RawServer.Status(
                200,
                $$"""{"task_id":"task-1","status":"success","result":{{Environment}}}"""
            )
        );
        using var permit = Calls.ClientOf(server);
        var task = await permit.Environments.StartCopyAsync(
            "shop",
            "staging",
            IntoProduction,
            cancellationToken: Stop
        );
        Assert.Null(task.Result);
        while (task.Status == TaskResultStatus.Processing)
        {
            task = await permit.Environments.GetCopyResultAsync(
                "shop",
                "staging",
                task.TaskId,
                TimeSpan.FromSeconds(20),
                Stop
            );
        }
        Assert.Equal(TaskResultStatus.Success, task.Status);
        Assert.Equal("text", task.Result?.Key);
        Assert.Equal(
            [
                $"POST {Environments}/staging/copy/async HTTP/1.1",
                $"GET {Environments}/staging/copy/async/task-1/result?wait=20 HTTP/1.1",
                $"GET {Environments}/staging/copy/async/task-1/result?wait=20 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
        Assert.Equal(
            """{"conflict_strategy":"overwrite","target_env":{"existing":"production"}}""",
            server.Requests[0].Body
        );
    }

    [Fact]
    public async Task Waits_for_a_copy_when_it_starts()
    {
        using var server = new RawServer(RawServer.Status(202, Processing));
        using var permit = Calls.ClientOf(server);
        var task = await permit.Environments.StartCopyAsync(
            "shop",
            "staging",
            IntoProduction,
            TimeSpan.FromSeconds(30),
            Stop
        );
        Assert.Equal((TaskResultStatus.Processing, "task-1"), (task.Status, task.TaskId));
        Assert.Equal(
            $"POST {Environments}/staging/copy/async?wait=30 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Theory]
    [InlineData("DUPLICATE_ENTITY")]
    [InlineData("ADDED_LATER")]
    public async Task Returns_the_error_of_a_copy_that_failed(string code)
    {
        using var server = new RawServer(
            RawServer.Status(
                200,
                $$$"""
                {"task_id":"task-1","status":"failure","error":
                {"id":"1","title":"Conflict","error_code":"{{{code}}}","message":"role"}}
                """
            )
        );
        using var permit = Calls.ClientOf(server);
        var task = await permit.Environments.GetCopyResultAsync(
            "shop",
            "staging",
            "task-1",
            cancellationToken: Stop
        );
        Assert.Equal(TaskResultStatus.Failure, task.Status);
        Assert.Null(task.Result);
        Assert.Equal(new ApiErrorCode(code), task.Error?.ErrorCode);
        Assert.Equal("role", task.Error?.Message);
        Assert.Equal(
            $"GET {Environments}/staging/copy/async/task-1/result HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Environment));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("environment", () =>
            permit.Environments.CreateAsync("shop", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("update", () =>
            permit.Environments.UpdateAsync("shop", "staging", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("copy", () =>
            permit.Environments.CopyAsync("shop", "staging", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("copy", () =>
            permit.Environments.StartCopyAsync("shop", "staging", null!, cancellationToken: Stop)
        );
        Assert.Equal(0, server.Connections);
    }
}
