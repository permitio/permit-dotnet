using System.Net;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitTests;

public class PathTests
{
    private const string Facts = "/v2/facts/{proj_id}/{env_id}";
    private const string NoScheme = "must start with http:// or https://.";
    private static readonly HttpMessageInvoker Client = new(
        new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false }
    );
    private static readonly ApiKey Key = new("synthetic-key");
    private static readonly Uri Address = new("http://localhost:7766");

    private static readonly string[] ApiRoutes =
    [
        $"{Facts}/users",
        $"{Facts}/users/{{user_id}}",
        $"{Facts}/users/{{user_id}}/roles",
        $"{Facts}/tenants/{{tenant_id}}",
        $"{Facts}/tenants/{{tenant_id}}/users",
        $"{Facts}/tenants/{{tenant_id}}/users/{{user_id}}",
    ];

    private static readonly string[] PdpRoutes =
    [
        "/facts/users",
        "/facts/users/{user_id}",
        "/facts/users/{user_id}/roles",
        "/facts/tenants/{tenant_id}/users/{user_id}",
    ];

    public static TheoryData<string> KeysThatNoPathCanHold =>
        [
            "",
            " ",
            "\u3000",
            ".",
            "..",
            "..\\users",
            "a\\..\\b",
            "/",
            "a/b",
            "../users",
            "a/",
            "a\0",
            "a\nb",
            "a\r",
            "\ta",
            "a\u007f",
            "a\u0085b",
            "a\ud800",
            "\udc00a",
            "\ude00\ud83d",
        ];

    public static TheoryData<string> KeysRefusedOnlyForThePdp =>
        ["a\\b", "a?b", "a#b", "a%2Fb", "%2e%2e", "a%00", "%41", "a;", ";"];

    public static TheoryData<string> KeysThatEveryPathCanHold =>
        [
            "anna",
            "user@example.com",
            "auth0|5f7c8ec7",
            "a b",
            "a+b",
            "a%b",
            "100%",
            "%zz",
            "a;b",
            "a&b=c",
            "...",
            ".a",
            "a.",
            "a..b",
            "~",
            "{user_id}",
            "a ",
            "\u00e9",
            "\u00e9 ",
            "e\u0301",
            "a\u200fb",
            "\u202ea",
            "\ufffd",
            "\ud83d\ude00",
        ];

    public static TheoryData<string, string> Reasons =>
        new()
        {
            { " ", "is null, empty or blank" },
            { "a/b", "holds a slash, which servers read as the end of the key" },
            { "a\\..", "has a dot segment, which means another path" },
            { "a\nb", "holds a control character" },
            { "a\ud800", "is not valid Unicode text" },
            { "a?b", "holds one of \\ ? #, which this client does not send" },
            { "a%2Fb", "holds a percent escape such as %2F, which this client does not send" },
            { "a;", "ends with a semicolon, which this client does not send" },
        };

    [Theory]
    [MemberData(nameof(Reasons))]
    public void Says_why_it_refuses_a_key(string key, string reason)
    {
        var error = Assert.Throws<ArgumentException>(() =>
            Endpoint.Pdp(Address, Key).Request(TestRoutes.GetUserFromPdp, new Query(), key)
        );
        Assert.Equal($"Users.GetAsync: user_id {reason}", error.Message);
    }

    [Theory]
    [MemberData(nameof(KeysThatNoPathCanHold))]
    public void Refuses_a_key_that_means_another_path(string key)
    {
        AssertRefused(Endpoint.Api(Address, Key), TestRoutes.GetUser, key);
        AssertRefused(Endpoint.Pdp(Address, Key), TestRoutes.GetUserFromPdp, key);
    }

    [Theory]
    [MemberData(nameof(KeysRefusedOnlyForThePdp))]
    public void Refuses_more_keys_for_the_pdp(string key)
    {
        AssertRefused(
            Endpoint.Pdp(Address, Key),
            TestRoutes.GetUserFromPdp,
            key,
            ", which this client does not send"
        );
        using var request = Endpoint
            .Api(Address, Key)
            .Request(TestRoutes.GetUser, new Query(), key);
        Assert.StartsWith("/users/", request.RequestUri!.PathAndQuery, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(KeysThatEveryPathCanHold))]
    public async Task Sends_every_other_key(string key)
    {
        await using var api = await RoutingServer.StartAsync(ApiRoutes);
        await using var pdp = await RoutingServer.StartAsync(PdpRoutes);
        var apiRoute = TestRoutes.Get(Target.Api, ApiRoutes[1]);
        var pdpRoute = TestRoutes.Get(Target.Pdp, PdpRoutes[1]);
        await SendAsync(Endpoint.Api(api.Url, Key).Request(apiRoute, new Query(), "p", "e", key));
        await SendAsync(Endpoint.Pdp(pdp.Url, Key).Request(pdpRoute, new Query(), key));
        Assert.Equal((ApiRoutes[1], key), (api.Last.Template, api.Last.Keys[^1]));
        Assert.Equal((PdpRoutes[1], key), (pdp.Last.Template, pdp.Last.Keys[^1]));
    }

    [Fact]
    public async Task No_generated_key_changes_the_route_of_the_api()
    {
        await using var server = await RoutingServer.StartAsync(ApiRoutes);
        var endpoint = Endpoint.Api(server.Url, Key);
        await AssertNoKeyChangesTheRouteAsync(
            server,
            endpoint,
            [.. ApiRoutes.Select(template => TestRoutes.Get(Target.Api, template))],
            GeneratedKeys.IsForbidden
        );
    }

    [Fact]
    public async Task No_generated_key_changes_the_route_of_the_pdp()
    {
        await using var server = await RoutingServer.StartAsync(PdpRoutes);
        var endpoint = Endpoint.Pdp(server.Url, Key);
        await AssertNoKeyChangesTheRouteAsync(
            server,
            endpoint,
            [.. PdpRoutes[1..].Select(template => TestRoutes.Get(Target.Pdp, template))],
            GeneratedKeys.IsForbiddenForPdp
        );
    }

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("/base")]
    [InlineData("/base/")]
    public void Keeps_the_path_of_the_address(string path)
    {
        var endpoint = Endpoint.Api(new Uri("https://api.example.com" + path), Key);
        using var request = endpoint.Request(TestRoutes.GetUser, new Query(), "anna");
        Assert.Equal(
            $"https://api.example.com{path.TrimEnd('/')}/users/anna",
            request.RequestUri!.AbsoluteUri
        );
        Assert.Equal(HttpMethod.Get, request.Method);
    }

    /// <summary>
    /// The zone names the network of the machine in which the server is. Without it, the request
    /// goes to another address.
    /// </summary>
    [Theory]
    [InlineData("http://[fe80::1%lo0]:7766", "fe80::1%lo0")]
    [InlineData("https://[fe80::1%eth0]", "fe80::1%eth0")]
    [InlineData("http://[::1]:7766", "::1")]
    public void Keeps_the_zone_of_the_address(string server, string host)
    {
        var endpoint = Endpoint.Pdp(new Uri(server + "/base/"), Key);
        using var request = endpoint.Request(TestRoutes.GetUser, new Query(), "anna");
        Assert.Equal(host, request.RequestUri!.IdnHost);
        Assert.Equal("/base/users/anna", request.RequestUri.AbsolutePath);
        Assert.Equal(new Uri(server).Port, request.RequestUri.Port);
        Assert.Equal(server, endpoint.Server);
    }

    [Theory]
    [InlineData]
    [InlineData("a", "b")]
    public void A_route_needs_one_key_for_each_placeholder(params string[] keys)
    {
        var endpoint = Endpoint.Api(Address, Key);
        var error = Assert.Throws<InvalidOperationException>(() =>
            endpoint.Request(TestRoutes.GetUser, new Query(), keys)
        );
        Assert.Equal(
            $"Users.GetAsync: {keys.Length} keys do not fill the path /users/{{user_id}}",
            error.Message
        );
    }

    [Fact]
    public async Task Sends_each_query_value_as_it_is()
    {
        await using var server = await RoutingServer.StartAsync(ApiRoutes);
        var query = new Query()
            .Add("search", "a&b=c+d #\u00e9\n/..")
            .Add("page", null)
            .Add("empty", "")
            .AddAll("tenant", ["t1", "2 "]);
        var route = TestRoutes.Get(Target.Api, ApiRoutes[0]);
        await SendAsync(Endpoint.Api(server.Url, Key).Request(route, query, "p", "e"));
        Assert.Equal(
            "/v2/facts/p/e/users"
                + "?search=a%26b%3Dc%2Bd%20%23%C3%A9%0A%2F..&empty=&tenant=t1&tenant=2%20",
            server.Last.Target
        );
        Assert.Equal(ApiRoutes[0], server.Last.Template);
    }

    [Fact]
    public void Refuses_a_query_value_with_half_of_a_surrogate_pair()
    {
        var error = Assert.Throws<ArgumentException>(() => new Query().Add("search", "ab\ud800"));
        Assert.Equal("The query parameter search is not valid Unicode text", error.Message);
    }

    [Theory]
    [InlineData("api.example.com/", NoScheme)]
    [InlineData("localhost:7766", NoScheme)]
    [InlineData("ftp://example.com", NoScheme)]
    [InlineData("file:///etc/hosts", NoScheme)]
    [InlineData("https://user:secret-text@example.com", "hold a user name or password.")]
    [InlineData("https://secret-text@example.com", "hold a user name or password.")]
    [InlineData("https://example.com?token=secret-text", "hold a query or a fragment.")]
    [InlineData("https://example.com?", "hold a query or a fragment.")]
    [InlineData("https://example.com#secret-text", "hold a query or a fragment.")]
    [InlineData("https://example.com/#", "hold a query or a fragment.")]
    [InlineData("https://secret-text\uff0f.example.com", "is not a valid name.")]
    [InlineData("https://-secret-text\u00fc.example.com", "is not a valid name.")]
    public void Refuses_an_address_that_is_not_one_of_a_server(string address, string reason)
    {
        var url = new Uri(address, UriKind.RelativeOrAbsolute);
        var api = Assert.Throws<ArgumentException>(() => Endpoint.Api(url, Key));
        var pdp = Assert.Throws<ArgumentException>(() => Endpoint.Pdp(url, Key));
        Assert.Equal("options.ApiUrl", api.ParamName);
        Assert.Equal("options.PdpUrl", pdp.ParamName);
        Assert.Contains(reason, api.Message, StringComparison.Ordinal);
        Assert.Contains(reason, pdp.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-text", api.ToString() + pdp, StringComparison.Ordinal);
    }

    [Fact]
    public void Needs_an_address() =>
        Assert.Throws<ArgumentNullException>("options.ApiUrl", () => Endpoint.Api(null!, Key));

    private static void AssertRefused(
        Endpoint endpoint,
        Route route,
        string key,
        string reason = ""
    )
    {
        var error = Assert.Throws<ArgumentException>(() =>
            endpoint.Request(route, new Query(), key)
        );
        Assert.StartsWith("Users.GetAsync: user_id ", error.Message, StringComparison.Ordinal);
        Assert.EndsWith(reason, error.Message, StringComparison.Ordinal);
        if (key.Length > 3)
        {
            Assert.DoesNotContain(key, error.Message, StringComparison.Ordinal);
        }
    }

    private static async Task AssertNoKeyChangesTheRouteAsync(
        RoutingServer server,
        Endpoint endpoint,
        Route[] routes,
        Predicate<string> isForbidden
    )
    {
        const int Runs = 5000;
        var generated = new GeneratedKeys(seed: 22190);
        var refused = 0;
        for (var i = 0; i < Runs; i++)
        {
            var route = routes[i % routes.Length];
            var template = route.Template;
            var key = generated.Next();
            var keys = Enumerable.Repeat("k", template.Count(c => c == '{')).ToArray();
            keys[i / routes.Length % keys.Length] = key;
            HttpRequestMessage? request = null;
            var error = Record.Exception(() =>
                request = endpoint.Request(route, new Query(), keys)
            );
            Assert.True(
                error is ArgumentException == isForbidden(key),
                $"{JsonSerializer.Serialize(key)} in {template}: {error?.Message ?? "accepted"}"
            );
            if (request is null)
            {
                refused++;
                continue;
            }
            await SendAsync(request);
            Assert.Equal(template, server.Last.Template);
            Assert.Equal(keys, server.Last.Keys);
        }
        Assert.InRange(refused, Runs / 5, Runs * 4 / 5);
        Assert.Equal(Runs - refused, server.Count);
    }

    private static async Task SendAsync(HttpRequestMessage request)
    {
        using (request)
        using (
            var response = await Client.SendAsync(request, TestContext.Current.CancellationToken)
        )
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
