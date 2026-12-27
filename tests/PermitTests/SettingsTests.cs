using Microsoft.Extensions.Configuration;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

public class SettingsTests
{
    private static readonly Dictionary<string, string> Variables = new()
    {
        ["PERMIT_API_KEY"] = "variable-key",
        ["PERMIT_API_URL"] = "https://api.example.com",
        ["PERMIT_PDP_URL"] = "http://pdp:7000",
    };

    /// <summary>
    /// Addresses that belong to no server, or that hold what an address must not.
    /// </summary>
    public static TheoryData<string> WrongAddresses =>
        [
            "localhost:7766",
            "pdp:7000",
            "canary",
            "/canary",
            "http://",
            "ftp://canary",
            "http://user:canary@pdp:7000",
            "http://pdp:7000?canary=1",
        ];

    /// <summary>Keys that a path cannot hold. An attribute cannot hold the last one.</summary>
    public static TheoryData<string> WrongKeys => ["", " ", "..", "a/b", "a\n", "\ud800"];

    [Fact]
    public void Have_defaults()
    {
        var settings = From(new PermitClientOptions { ApiKey = "test-key" });
        Assert.Equal("test-key", KeyFor(settings.Api));
        Assert.Equal("test-key", KeyFor(settings.Pdp));
        Assert.Equal("https://api.permit.io", settings.Api.Server);
        Assert.Equal("http://localhost:7766", settings.Pdp.Server);
        Assert.Equal(TimeSpan.FromSeconds(30), settings.Transport.ApiLimit);
        Assert.Equal(TimeSpan.FromSeconds(30), settings.Transport.PdpLimit);
        Assert.Equal(3, settings.Transport.MaxRetries);
        Assert.Null(settings.Scope);
        Assert.Null(settings.Transport.ConfigureHandler);
        Assert.Equal(Facts.ToApi, settings.Facts);
        Assert.Equal("default", settings.Decisions.Tenant);
        Assert.Empty(settings.Decisions.Context);
    }

    [Fact]
    public void Come_from_the_environment_when_no_option_is_set()
    {
        var settings = From(new PermitClientOptions(), Variables);
        Assert.Equal("variable-key", KeyFor(settings.Api));
        Assert.Equal("https://api.example.com", settings.Api.Server);
        Assert.Equal("http://pdp:7000", settings.Pdp.Server);
    }

    [Fact]
    public void Prefer_an_option_to_its_variable()
    {
        var options = new PermitClientOptions
        {
            ApiKey = "test-key",
            ApiUrl = new Uri("https://other.example.com"),
            PdpUrl = new Uri("http://localhost:7766"),
        };
        var settings = From(options, Variables);
        Assert.Equal("test-key", KeyFor(settings.Pdp));
        Assert.Equal("https://other.example.com", settings.Api.Server);
        Assert.Equal("http://localhost:7766", settings.Pdp.Server);
    }

    [Fact]
    public void Ignore_an_empty_variable()
    {
        var empty = Variables.ToDictionary(variable => variable.Key, _ => "");
        var settings = From(new PermitClientOptions { ApiKey = "test-key" }, empty);
        Assert.Equal("https://api.permit.io", settings.Api.Server);
        Assert.Equal("http://localhost:7766", settings.Pdp.Server);
        var error = Assert.Throws<ArgumentException>("options.ApiKey", () =>
            From(new PermitClientOptions(), empty)
        );
        Assert.StartsWith(
            "There is no API key. Set ApiKey in the options, or the environment variable"
                + " PERMIT_API_KEY.",
            error.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void Do_not_replace_a_blank_option_with_its_variable()
    {
        var options = new PermitClientOptions { ApiKey = "" };
        Assert.Throws<ArgumentException>("options.ApiKey", () => From(options, Variables));
    }

    [Theory]
    [InlineData("canary\n")]
    [InlineData(" ")]
    public void Name_the_variable_with_a_wrong_key(string key)
    {
        var error = Assert.Throws<ArgumentException>("PERMIT_API_KEY", () =>
            From(new PermitClientOptions(), new() { ["PERMIT_API_KEY"] = key })
        );
        Assert.DoesNotContain("canary", error.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(WrongAddresses))]
    public void Name_the_variable_with_a_wrong_address(string address)
    {
        foreach (var variable in new[] { "PERMIT_API_URL", "PERMIT_PDP_URL" })
        {
            var error = Assert.Throws<ArgumentException>(variable, () =>
                From(
                    new PermitClientOptions { ApiKey = "test-key" },
                    new() { [variable] = address }
                )
            );
            Assert.DoesNotContain("canary", error.ToString(), StringComparison.Ordinal);
        }
    }

    [Theory]
    [MemberData(nameof(WrongAddresses))]
    public void Name_the_option_with_a_wrong_address(string address)
    {
        if (!Uri.TryCreate(address, UriKind.RelativeOrAbsolute, out var url))
        {
            return;
        }
        var error = Assert.Throws<ArgumentException>("options.PdpUrl", () =>
            From(new PermitClientOptions { ApiKey = "test-key", PdpUrl = url })
        );
        Assert.DoesNotContain("canary", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Have_a_time_limit_for_each_server()
    {
        var options = new PermitClientOptions
        {
            ApiKey = "test-key",
            Timeout = TimeSpan.FromSeconds(5),
            PdpTimeout = TimeSpan.FromSeconds(1),
        };
        Assert.Equal((5, 1), LimitsOf(From(options)));
        options.ApiTimeout = TimeSpan.FromSeconds(2);
        Assert.Equal((2, 1), LimitsOf(From(options)));
        options.PdpTimeout = null;
        Assert.Equal((2, 5), LimitsOf(From(options)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(0.5)]
    [InlineData(86_400_001)]
    public void Refuse_a_time_limit_that_cannot_work(double milliseconds)
    {
        var limit = TimeSpan.FromMilliseconds(milliseconds);
        Assert.Throws<ArgumentOutOfRangeException>("options.Timeout", () =>
            From(new PermitClientOptions { ApiKey = "test-key", Timeout = limit })
        );
        Assert.Throws<ArgumentOutOfRangeException>("options.ApiTimeout", () =>
            From(new PermitClientOptions { ApiKey = "test-key", ApiTimeout = limit })
        );
        Assert.Throws<ArgumentOutOfRangeException>("options.PdpTimeout", () =>
            From(new PermitClientOptions { ApiKey = "test-key", PdpTimeout = limit })
        );
    }

    [Theory]
    [InlineData(1)]
    [InlineData(86_400_000)]
    public void Accept_the_shortest_and_the_longest_time_limit(double milliseconds)
    {
        var limit = TimeSpan.FromMilliseconds(milliseconds);
        var settings = From(new PermitClientOptions { ApiKey = "test-key", Timeout = limit });
        Assert.Equal((limit, limit), (settings.Transport.ApiLimit, settings.Transport.PdpLimit));
        using var timer = new CancellationTokenSource(settings.Transport.ApiLimit);
    }

    [Fact]
    public void Can_turn_retries_off_and_refuse_a_negative_number()
    {
        var options = new PermitClientOptions { ApiKey = "test-key", MaxRetries = 0 };
        Assert.Equal(0, From(options).Transport.MaxRetries);
        options.MaxRetries = -1;
        Assert.Throws<ArgumentOutOfRangeException>("options.MaxRetries", () => From(options));
    }

    [Fact]
    public void Can_name_the_scope()
    {
        var options = new PermitClientOptions
        {
            ApiKey = "test-key",
            Project = "main",
            Environment = "production",
        };
        var expected = new Scope { Project = "main", Environment = "production" };
        Assert.Equal(expected, From(options).Scope);
    }

    [Fact]
    public void Refuse_a_project_and_an_environment_without_the_other()
    {
        var options = new PermitClientOptions { ApiKey = "test-key", Environment = "production" };
        var error = Assert.Throws<ArgumentException>("options.Project", () => From(options));
        Assert.StartsWith(
            "An environment needs its project. Set Project in the options too.",
            error.Message,
            StringComparison.Ordinal
        );
        (options.Project, options.Environment) = ("main", null);
        error = Assert.Throws<ArgumentException>("options.Environment", () => From(options));
        Assert.StartsWith(
            "A project needs an environment. Set Environment in the options too.",
            error.Message,
            StringComparison.Ordinal
        );
    }

    [Theory]
    [MemberData(nameof(WrongKeys))]
    public void Refuse_a_scope_that_no_path_can_hold(string key)
    {
        var options = new PermitClientOptions
        {
            ApiKey = "test-key",
            Project = key,
            Environment = "production",
        };
        Assert.Throws<ArgumentException>("options.Project", () => From(options));
        (options.Project, options.Environment) = ("main", key);
        Assert.Throws<ArgumentException>("options.Environment", () => From(options));
    }

    /// <summary>A setting without effect would look as if the client waited.</summary>
    [Fact]
    public void Refuse_a_wait_that_nothing_would_do()
    {
        var options = new PermitClientOptions
        {
            ApiKey = "test-key",
            WaitForSync = TimeSpan.FromSeconds(3),
        };
        Assert.Throws<ArgumentException>("options.WaitForSync", () => From(options));
        options.SyncPolicy = SyncPolicy.Fail;
        Assert.Throws<ArgumentException>("options.WaitForSync", () => From(options));
        options.WaitForSync = null;
        Assert.Throws<ArgumentException>("options.SyncPolicy", () => From(options));
        options.FactsViaPdp = true;
        Assert.Throws<ArgumentException>("options.SyncPolicy", () => From(options));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(864_000_000_001)]
    public void Refuse_a_wait_that_is_out_of_range(long ticks)
    {
        var options = new PermitClientOptions
        {
            ApiKey = "test-key",
            FactsViaPdp = true,
            WaitForSync = TimeSpan.FromTicks(ticks),
        };
        Assert.Throws<ArgumentOutOfRangeException>("options.WaitForSync", () => From(options));
        (options.WaitForSync, options.SyncPolicy) = (TimeSpan.Zero, (SyncPolicy)2);
        Assert.Throws<ArgumentOutOfRangeException>("options.SyncPolicy", () => From(options));
    }

    /// <summary>The PDP writes to the environment of its own API key.</summary>
    [Fact]
    public void Refuse_a_scope_for_facts_that_go_through_the_pdp()
    {
        var options = new PermitClientOptions
        {
            ApiKey = "test-key",
            FactsViaPdp = true,
            Project = "main",
            Environment = "production",
        };
        Assert.Throws<ArgumentException>("options.Project", () => From(options));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Refuse_a_blank_default_tenant(string tenant)
    {
        var options = new PermitClientOptions { ApiKey = "test-key", DefaultTenant = tenant };
        Assert.Throws<ArgumentException>("options.DefaultTenant", () => From(options));
        options.DefaultTenant = null;
        Assert.Null(From(options).Decisions.Tenant);
    }

    [Fact]
    public void Refuse_a_context_that_no_request_can_hold()
    {
        var context = new Dictionary<string, object?> { ["limit"] = double.NaN };
        var options = new PermitClientOptions { ApiKey = "test-key", Context = context };
        var error = Assert.Throws<ArgumentException>(() => From(options));
        Assert.Equal("options.Context holds a number that is not finite.", error.Message);
    }

    [Fact]
    public void Do_not_change_with_the_options()
    {
        var options = new PermitClientOptions
        {
            ApiKey = "test-key",
            Project = "main",
            Environment = "production",
        };
        var settings = From(options);
        options.ApiKey = "other-key";
        options.PdpUrl = new Uri("http://other:7000");
        options.Project = "other";
        Assert.Equal("test-key", KeyFor(settings.Pdp));
        Assert.Equal("http://localhost:7766", settings.Pdp.Server);
        Assert.Equal("main", settings.Scope!.Project);
    }

    [Fact]
    public void Can_be_read_from_a_configuration()
    {
        var options = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ApiKey"] = "test-key",
                    ["PdpUrl"] = "http://pdp:7000",
                    ["PdpTimeout"] = "00:00:02",
                    ["MaxRetries"] = "1",
                    ["Project"] = "main",
                    ["Environment"] = "production",
                    ["DefaultTenant"] = "acme",
                    ["Context:region"] = "eu",
                }
            )
            .Build()
            .Get<PermitClientOptions>()!;
        var settings = From(options);
        Assert.Equal("http://pdp:7000", settings.Pdp.Server);
        Assert.Equal((30, 2), LimitsOf(settings));
        Assert.Equal(1, settings.Transport.MaxRetries);
        Assert.Equal("production", settings.Scope!.Environment);
        Assert.Equal("acme", settings.Decisions.Tenant);
        Assert.Equal("eu", settings.Decisions.Context["region"]?.ToString());
    }

    [Fact]
    public void Read_the_wait_from_a_configuration()
    {
        var options = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ApiKey"] = "test-key",
                    ["FactsViaPdp"] = "true",
                    ["WaitForSync"] = "00:00:02",
                    ["SyncPolicy"] = "Fail",
                }
            )
            .Build()
            .Get<PermitClientOptions>()!;
        var facts = From(options).Facts;
        Assert.Equal(new SyncWait(TimeSpan.FromSeconds(2), SyncPolicy.Fail), facts.Wait);
        Assert.True(facts.ViaPdp);
    }

    private static ClientSettings From(
        PermitClientOptions options,
        Dictionary<string, string>? variables = null
    ) => ClientSettings.From(options, name => variables?.GetValueOrDefault(name));

    private static string? KeyFor(Endpoint endpoint)
    {
        using var request = endpoint.Request(TestRoutes.GetUser, new Query(), "k");
        return request.Headers.Authorization!.Parameter;
    }

    private static (double Api, double Pdp) LimitsOf(ClientSettings settings) =>
        (settings.Transport.ApiLimit.TotalSeconds, settings.Transport.PdpLimit.TotalSeconds);
}
