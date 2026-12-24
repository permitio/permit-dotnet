using System.Text.Json;
using System.Text.Json.Nodes;
using PermitSDK;

namespace PermitTests;

/// <summary>What the client sends to the PDP, and what it refuses to send.</summary>
public class QuestionTests
{
    private const string Allowed = """{"allow":true}""";

    private static readonly DateTime SomeDay = new(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    /// <summary>Keys that would ask another question than the caller meant.</summary>
    public static TheoryData<string> Blank => ["", " ", "\t\n"];

    [Theory]
    [InlineData("document", "")]
    [InlineData("document:report-7", "\"key\": \"report-7\",")]
    [InlineData("document:a:b", "\"key\": \"a:b\",")]
    public async Task A_text_names_the_type_and_the_object(string text, string key)
    {
        var body = await BodyOfAsync(permit => permit.CheckAsync("u", "read", text, null, Stop));
        AssertJson(
            $$"""
            {
              "user": {"key": "u"},
              "action": "read",
              "resource": {
                "type": "document",
                {{key}}
                "tenant": "default",
                "context": {"tenant": "default"}
              }
            }
            """,
            body
        );
    }

    [Fact]
    public async Task Sends_everything_that_is_set()
    {
        var user = new User("u")
        {
            Email = "ada@example.com",
            FirstName = "Ada",
            LastName = "L",
            Attributes = new Dictionary<string, object?> { ["age"] = 36, ["team"] = null },
        };
        var resource = new Resource("document")
        {
            Key = "report-7",
            Tenant = "acme",
            Attributes = new Dictionary<string, object?> { ["private"] = false },
            Context = new Dictionary<string, object?> { ["tenant"] = "other", ["ip"] = "::1" },
        };
        var context = new Dictionary<string, object?> { ["channel"] = "web" };
        var body = await BodyOfAsync(permit =>
            permit.CheckAsync(user, "read", resource, context, Stop)
        );
        AssertJson(
            """
            {
              "user": {
                "key": "u",
                "email": "ada@example.com",
                "first_name": "Ada",
                "last_name": "L",
                "attributes": {"age": 36, "team": null}
              },
              "action": "read",
              "resource": {
                "type": "document",
                "key": "report-7",
                "tenant": "acme",
                "attributes": {"private": false},
                "context": {"tenant": "other", "ip": "::1"}
              },
              "context": {"channel": "web"}
            }
            """,
            body
        );
    }

    [Fact]
    public async Task Leaves_out_what_is_empty()
    {
        var none = new Dictionary<string, object?>();
        var user = new User("u") { Attributes = none };
        var resource = new Resource("document") { Attributes = none, Context = none };
        var body = await BodyOfAsync(permit =>
            permit.CheckAsync(user, "read", resource, none, Stop)
        );
        AssertJson(
            """
            {
              "user": {"key": "u"},
              "action": "read",
              "resource": {
                "type": "document",
                "tenant": "default",
                "context": {"tenant": "default"}
              }
            }
            """,
            body
        );
    }

    [Fact]
    public async Task A_bulk_check_sends_each_check_with_its_own_context()
    {
        CheckRequest[] checks =
        [
            new("u", "read", "document:a") { Context = Json("""{"own":1,"both":{"b":2}}""") },
            new("v", "edit", new Resource("document") { Tenant = "acme" }),
        ];
        var body = await BodyOfAsync(
            permit => permit.BulkCheckAsync(checks, Json("""{"both":{"a":1,"b":1}}"""), Stop),
            """{"allow":[{"allow":true},{"allow":true}]}"""
        );
        AssertJson(
            """
            [
              {
                "user": {"key": "u"},
                "action": "read",
                "resource": {
                  "type": "document",
                  "key": "a",
                  "tenant": "default",
                  "context": {"tenant": "default"}
                },
                "context": {"both": {"a": 1, "b": 2}, "own": 1}
              },
              {
                "user": {"key": "v"},
                "action": "edit",
                "resource": {
                  "type": "document",
                  "tenant": "acme",
                  "context": {"tenant": "acme"}
                },
                "context": {"both": {"a": 1, "b": 1}}
              }
            ]
            """,
            body
        );
    }

    [Fact]
    public async Task A_bulk_check_leaves_the_contexts_of_the_caller_as_they_are()
    {
        Dictionary<string, object?> shared = new()
        {
            ["both"] = new Dictionary<string, object?> { ["a"] = 1 },
        };
        Dictionary<string, object?> own = new()
        {
            ["both"] = new Dictionary<string, object?> { ["b"] = 2 },
            ["own"] = 3,
        };
        var check = new CheckRequest("u", "read", "document") { Context = own };
        var body = await BodyOfAsync(
            permit => permit.BulkCheckAsync([check], shared, Stop),
            """{"allow":[{"allow":true}]}"""
        );
        Assert.Contains("""{"both":{"a":1,"b":2},"own":3}""", body, StringComparison.Ordinal);
        Assert.Equal("""{"both":{"a":1}}""", JsonSerializer.Serialize(shared));
        Assert.Equal("""{"both":{"b":2},"own":3}""", JsonSerializer.Serialize(own));
    }

    [Fact]
    public async Task Filtering_asks_for_each_object_in_one_bulk_check()
    {
        var body = await BodyOfAsync(
            permit =>
                permit.FilterObjectsAsync(
                    "u",
                    "read",
                    ["a", "b"],
                    key => new Resource("document") { Key = key, Tenant = "acme" },
                    Json("""{"channel":"web"}"""),
                    Stop
                ),
            """{"allow":[{"allow":true},{"allow":true}]}"""
        );
        var expected = "ab".Select(key => $$"""
            {
              "user": {"key": "u"},
              "action": "read",
              "resource": {
                "type": "document",
                "key": "{{key}}",
                "tenant": "acme",
                "context": {"tenant": "acme"}
              },
              "context": {"channel": "web"}
            }
            """
        );
        AssertJson($"[{string.Join(',', expected)}]", body);
    }

    [Fact]
    public async Task A_check_in_all_tenants_adds_no_tenant()
    {
        const string Reply = """{"allowed_tenants":[]}""";
        var context = Json("""{"channel":"web"}""");
        var plain = await BodyOfAsync(
            permit => permit.CheckInAllTenantsAsync("u", "read", "document:a", context, Stop),
            Reply
        );
        AssertJson(
            """
            {
              "user": {"key": "u"},
              "action": "read",
              "resource": {"type": "document", "key": "a"},
              "context": {"channel": "web"}
            }
            """,
            plain
        );
        var resource = new Resource("document") { Tenant = "acme", Context = context };
        var named = await BodyOfAsync(
            permit => permit.CheckInAllTenantsAsync("u", "read", resource, null, Stop),
            Reply
        );
        AssertJson(
            """
            {
              "user": {"key": "u"},
              "action": "read",
              "resource": {
                "type": "document",
                "tenant": "acme",
                "context": {"channel": "web"}
              }
            }
            """,
            named
        );
    }

    [Fact]
    public async Task Sends_the_other_questions()
    {
        var context = Json("""{"channel":"web"}""");
        var url = await BodyOfAsync(permit =>
            permit.CheckUrlAsync("u", "GET", "https://a.example/?b=1", "acme", context, Stop)
        );
        AssertJson(
            """
            {
              "user": {"key": "u"},
              "http_method": "GET",
              "url": "https://a.example/?b=1",
              "tenant": "acme",
              "context": {"channel": "web"}
            }
            """,
            url
        );
        var tenants = await BodyOfAsync(
            permit => permit.GetUserTenantsAsync("u", context, Stop),
            "[]"
        );
        AssertJson("""{"user": {"key": "u"}, "context": {"channel": "web"}}""", tenants);
        var users = await BodyOfAsync(
            permit => permit.GetAuthorizedUsersAsync("read", "document:a", context, Stop),
            """{"resource":"document:a","tenant":"default","users":{}}"""
        );
        AssertJson(
            """
            {
              "action": "read",
              "resource": {
                "type": "document",
                "key": "a",
                "tenant": "default",
                "context": {"tenant": "default"}
              },
              "context": {"channel": "web"}
            }
            """,
            users
        );
        var all = await BodyOfAsync(permit => permit.GetUserPermissionsAsync(new("u"), Stop), "{}");
        AssertJson("""{"user": {"key": "u"}}""", all);
        var query = new UserPermissionsQuery("u")
        {
            Tenants = ["acme"],
            Resources = ["document:a", "document:b"],
            ResourceTypes = ["document"],
            Context = context,
        };
        var some = await BodyOfAsync(permit => permit.GetUserPermissionsAsync(query, Stop), "{}");
        AssertJson(
            """
            {
              "user": {"key": "u"},
              "tenants": ["acme"],
              "resources": ["document:a", "document:b"],
              "resource_types": ["document"],
              "context": {"channel": "web"}
            }
            """,
            some
        );
    }

    /// <summary>Two objects are merged whatever .NET type they have.</summary>
    [Fact]
    public async Task The_context_of_a_call_wins_over_that_of_the_client()
    {
        var client = new Dictionary<string, object?>
        {
            ["kept"] = 1,
            ["replaced"] = new[] { 1 },
            ["cleared"] = "text",
            ["became_text"] = Json("""{"a":1}"""),
            ["became_object"] = "text",
            ["typed"] = new Dictionary<string, string> { ["a"] = "client", ["b"] = "client" },
            ["deep"] = Json("""{"x":{"a":1,"b":1}}"""),
        };
        var call = new Dictionary<string, object?>
        {
            ["replaced"] = new[] { 2 },
            ["cleared"] = null,
            ["became_text"] = "text",
            ["became_object"] = Json("""{"a":1}"""),
            ["typed"] = new JsonObject { ["b"] = "call" },
            ["deep"] = Json("""{"x":{"b":2}}"""),
            ["added"] = true,
        };
        var body = await BodyOfAsync(
            permit => permit.GetUserTenantsAsync("u", call, Stop),
            "[]",
            options => options.Context = client
        );
        AssertJson(
            """
            {
              "user": {"key": "u"},
              "context": {
                "kept": 1,
                "replaced": [2],
                "cleared": null,
                "became_text": "text",
                "became_object": {"a": 1},
                "typed": {"a": "client", "b": "call"},
                "deep": {"x": {"a": 1, "b": 2}},
                "added": true
              }
            }
            """,
            body
        );
    }

    [Fact]
    public async Task Every_question_has_the_context_and_the_tenant_of_the_client()
    {
        using var server = new RawServer(RawServer.Status(401));
        using var client = Calls.ClientOf(server, options =>
        {
            options.Context = Json("""{"region":"eu"}""");
            options.DefaultTenant = "main";
        });
        using var scoped = client.WithScope("other", "staging");
        using var permit = scoped.WithTimeout(TimeSpan.FromSeconds(20));
        Func<Task>[] questions =
        [
            () => permit.CheckAsync("u", "read", "document", null, Stop),
            () => permit.BulkCheckAsync([new("u", "read", "document")], null, Stop),
            () => permit.FilterObjectsAsync("u", "read", ["a"], _ => "document", null, Stop),
            () => permit.GetAuthorizedUsersAsync("read", "document", null, Stop),
            () => permit.CheckInAllTenantsAsync("u", "read", "document", null, Stop),
            () => permit.CheckUrlAsync("u", "GET", "/", "acme", null, Stop),
            () => permit.GetUserPermissionsAsync(new("u"), Stop),
            () => permit.GetUserTenantsAsync("u", null, Stop),
        ];
        foreach (var ask in questions)
        {
            await Assert.ThrowsAsync<PermitUnauthorizedException>(ask);
        }
        Assert.All(server.Requests, request =>
            Assert.Contains("\"context\":{\"region\":\"eu\"}}", request.Body)
        );
        Assert.Equal(
            [true, true, true, true, false, false, false, false],
            server.Requests.Select(request =>
                request.Body.Contains("\"tenant\":\"main\",\"context\":{\"tenant\":\"main\"}")
            )
        );
    }

    [Fact]
    public async Task Without_a_default_tenant_the_resource_must_name_one()
    {
        using var server = new RawServer(
            RawServer.Status(200, Allowed),
            RawServer.Status(200, """{"allowed_tenants":[]}""")
        );
        using var permit = Calls.ClientOf(server, options => options.DefaultTenant = null);
        var named = new Resource("document") { Tenant = "acme" };
        var other = new Resource("document") { Context = Json("""{"tenant":"acme"}""") };
        Func<Task>[] refused =
        [
            () => permit.CheckAsync("u", "read", "document:a", null, Stop),
            () => permit.CheckAsync("u", "read", other, null, Stop),
            () => permit.CheckAsync("u", "read", "document", Json("""{"tenant":"a"}"""), Stop),
            () => permit.BulkCheckAsync([new("u", "a", named), new("u", "a", other)], null, Stop),
            () => permit.FilterObjectsAsync("u", "read", ["a"], _ => other, null, Stop),
            () => permit.GetAuthorizedUsersAsync("read", "document:a", null, Stop),
        ];
        foreach (var ask in refused)
        {
            var error = await Assert.ThrowsAsync<ArgumentException>(ask);
            Assert.StartsWith(
                "A resource of the type document has no tenant, and the client has no default"
                    + " one. Set Tenant on the resource, or DefaultTenant in the options.",
                error.Message,
                StringComparison.Ordinal
            );
        }
        Assert.Equal(0, server.Connections);
        Assert.True(await permit.CheckAsync("u", "read", named, null, Stop));
        Assert.Empty(await permit.CheckInAllTenantsAsync("u", "read", "document", null, Stop));
    }

    [Theory]
    [InlineData("acme", "acme")]
    [InlineData("!~", "!~")]
    [InlineData("a b", null)]
    [InlineData("a\r\nX-Other: 1", null)]
    [InlineData("\u05d0", null)]
    [InlineData("\u007f", null)]
    public async Task Names_the_tenant_in_a_header_if_one_can_hold_it(string key, string? expected)
    {
        using var server = new RawServer(RawServer.Status(200, Allowed));
        using var permit = Calls.ClientOf(server);
        await permit.CheckAsync("u", "read", new Resource("d") { Tenant = key }, null, Stop);
        await permit.CheckUrlAsync("u", "GET", "/", key, null, Stop);
        foreach (var request in server.Requests)
        {
            Assert.Equal(expected, request.Header("X-Tenant-ID"));
            Assert.Null(request.Header("X-Other"));
            var body = JsonNode.Parse(request.Body)!;
            Assert.Equal(key, (string?)(body["tenant"] ?? body["resource"]!["tenant"]));
        }
        await permit.CheckAsync("u", "read", "d", null, Stop);
        Assert.Equal("default", server.Requests[2].Header("X-Tenant-ID"));
    }

    [Theory]
    [MemberData(nameof(Blank))]
    public void Refuses_a_blank_key(string blank)
    {
        Action[] refused =
        [
            () => _ = new User(blank),
            () => _ = User.FromString(blank),
            () => _ = new Resource(blank),
            () => _ = new Resource("document") { Key = blank },
            () => _ = new Resource("document") { Tenant = blank },
            () => _ = Resource.FromString(blank),
            () => _ = Resource.FromString("document:" + blank),
            () => _ = Resource.FromString(blank + ":report-7"),
            () => _ = new CheckRequest("u", blank, "document"),
            () => _ = new CheckRequest("u", "read", "document:" + blank),
            () => _ = new UserPermissionsQuery("u") { Tenants = [blank] },
            () => _ = new UserPermissionsQuery("u") { Resources = ["document:a", blank] },
            () => _ = new UserPermissionsQuery("u") { ResourceTypes = [blank] },
        ];
        Assert.All(refused, act => Assert.Throws<ArgumentException>(act));
    }

    [Theory]
    [MemberData(nameof(Blank))]
    public async Task Refuses_a_blank_argument_before_it_sends_anything(string blank)
    {
        using var server = new RawServer(RawServer.Status(200, Allowed));
        using var permit = Calls.ClientOf(server);
        Func<Task>[] refused =
        [
            () => permit.CheckAsync(blank, "read", "document", null, Stop),
            () => permit.CheckAsync("u", blank, "document", null, Stop),
            () => permit.CheckAsync("u", "read", "document:" + blank, null, Stop),
            () => permit.FilterObjectsAsync<string>("u", blank, [], _ => "document", null, Stop),
            () => permit.FilterObjectsAsync("u", "a", [""], key => "document:" + key, null, Stop),
            () => permit.CheckInAllTenantsAsync("u", blank, "document", null, Stop),
            () => permit.CheckUrlAsync("u", blank, "/", "acme", null, Stop),
            () => permit.CheckUrlAsync("u", "GET", blank, "acme", null, Stop),
            () => permit.CheckUrlAsync("u", "GET", "/", blank, null, Stop),
            () => permit.GetAuthorizedUsersAsync(blank, "document", null, Stop),
        ];
        foreach (var ask in refused)
        {
            await Assert.ThrowsAsync<ArgumentException>(ask);
        }
        Assert.Equal(0, server.Connections);
    }

    /// <summary>A lost key must not turn the question into one about the type.</summary>
    [Fact]
    public void Refuses_null_for_the_key_and_the_tenant_of_a_resource()
    {
        Assert.Throws<ArgumentNullException>("Key", () => new Resource("d") { Key = null! });
        Assert.Throws<ArgumentNullException>("Tenant", () => new Resource("d") { Tenant = null! });
        Assert.Throws<ArgumentNullException>("text", () => Resource.FromString(null!));
    }

    [Fact]
    public async Task Refuses_null_in_place_of_an_argument()
    {
        using var server = new RawServer(RawServer.Status(200, Allowed));
        using var permit = Calls.ClientOf(server);
        Dictionary<string, Func<Task>> refused = new()
        {
            ["user"] = () => permit.CheckAsync((User)null!, "read", "document", null, Stop),
            ["action"] = () => permit.CheckAsync("u", null!, "document", null, Stop),
            ["resource"] = () => permit.CheckAsync("u", "read", (Resource)null!, null, Stop),
            ["checks"] = () => permit.BulkCheckAsync(null!, null, Stop),
            ["objects"] = () =>
                permit.FilterObjectsAsync<string>("u", "a", null!, _ => "document", null, Stop),
            ["resourceOf"] = () =>
                permit.FilterObjectsAsync<string>("u", "a", [], null!, null, Stop),
            ["httpMethod"] = () => permit.CheckUrlAsync("u", null!, "/", "acme", null, Stop),
            ["url"] = () => permit.CheckUrlAsync("u", "GET", null!, "acme", null, Stop),
            ["tenant"] = () => permit.CheckUrlAsync("u", "GET", "/", null!, null, Stop),
            ["query"] = () => permit.GetUserPermissionsAsync(null!, Stop),
        };
        foreach (var (name, ask) in refused)
        {
            await Assert.ThrowsAsync<ArgumentNullException>(name, ask);
        }
        User nobody = null!;
        await Assert.ThrowsAsync<ArgumentNullException>("user", () =>
            permit.FilterObjectsAsync<string>(nobody, "a", [], _ => "document", null, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("user", () =>
            permit.CheckInAllTenantsAsync(nobody, "read", "document", null, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("user", () =>
            permit.CheckUrlAsync(nobody, "GET", "/", "acme", null, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("user", () =>
            permit.GetUserTenantsAsync(nobody, null, Stop)
        );
        Assert.Throws<ArgumentNullException>("user", () => new UserPermissionsQuery(nobody));
        await Assert.ThrowsAsync<ArgumentNullException>("action", () =>
            permit.GetAuthorizedUsersAsync(null!, "document", null, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("resource", () =>
            permit.GetAuthorizedUsersAsync("read", (Resource)null!, null, Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>("checks", () =>
            permit.BulkCheckAsync([null!], null, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public void Refuses_a_type_that_is_an_object()
    {
        var error = Assert.Throws<ArgumentException>("type", () => new Resource("document:a"));
        Assert.StartsWith(
            "A resource type has no colon. Set Key to name an object of the type.",
            error.Message,
            StringComparison.Ordinal
        );
    }

    /// <summary>An empty filter could mean no object or every object.</summary>
    [Fact]
    public void Refuses_a_filter_without_a_key()
    {
        var error = Assert.Throws<ArgumentException>("Tenants", () =>
            new UserPermissionsQuery("u") { Tenants = [] }
        );
        Assert.StartsWith(
            "The filter is empty or has a blank key. Leave it out only to list everything. If"
                + " nothing may be listed, do not make the call.",
            error.Message,
            StringComparison.Ordinal
        );
        Assert.Throws<ArgumentException>("Resources", () =>
            new UserPermissionsQuery("u") { Resources = [] }
        );
        Assert.Throws<ArgumentException>("ResourceTypes", () =>
            new UserPermissionsQuery("u") { ResourceTypes = [] }
        );
        var all = new UserPermissionsQuery("u") { Tenants = null };
        Assert.Null(all.Tenants);
    }

    [Fact]
    public async Task Refuses_a_value_that_json_does_not_have()
    {
        using var server = new RawServer(RawServer.Status(200, Allowed));
        using var permit = Calls.ClientOf(server, options => options.Context = Json("{\"a\":1}"));
        var wrong = new Dictionary<string, object?> { ["at"] = SomeDay };
        var user = new User("u") { Attributes = wrong };
        var resource = new Resource("document") { Attributes = wrong };
        Dictionary<string, Func<Task>> refused = new()
        {
            ["User.attributes"] = () => permit.CheckAsync(user, "read", "document", null, Stop),
            ["Resource.attributes"] = () => permit.CheckAsync("u", "read", resource, null, Stop),
            ["Request.context"] = () => permit.CheckAsync("u", "read", "document", wrong, Stop),
            ["User.key"] = () => permit.CheckAsync("\ud800", "read", "document", null, Stop),
            ["CheckRequest.action"] = () =>
                permit.CheckAsync("u", "\ud800", "document", null, Stop),
            ["UserPermissionsQuery.tenants"] = () =>
                permit.GetUserPermissionsAsync(new("u") { Tenants = ["\ud800"] }, Stop),
            ["UrlCheck.url"] = () => permit.CheckUrlAsync("u", "GET", "/\ud800", "a", null, Stop),
            ["AuthorizedUsersQuery.action"] = () =>
                permit.GetAuthorizedUsersAsync("\ud800", "document", null, Stop),
        };
        foreach (var (place, ask) in refused)
        {
            var error = await Assert.ThrowsAsync<ArgumentException>(ask);
            Assert.StartsWith(place, error.Message, StringComparison.Ordinal);
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Sends_a_large_number_in_each_place_of_a_question()
    {
        using var server = new RawServer(RawServer.Status(401));
        using var permit = Calls.ClientOf(server);
        var large = new Dictionary<string, object?> { ["amount"] = decimal.MaxValue };
        var user = new User("u") { Attributes = large };
        var resource = new Resource("document") { Attributes = large, Context = large };
        var evaluation = new AuthZenEvaluation(
            new AuthZenSubject("user", "u") { Properties = large },
            "read",
            new AuthZenResource("document") { Id = "a", Properties = large }
        )
        {
            Context = large,
        };
        Dictionary<Func<Task>, int> questions = new()
        {
            [() => permit.CheckAsync(user, "read", resource, large, Stop)] = 4,
            [() => permit.CheckInAllTenantsAsync(user, "read", resource, large, Stop)] = 4,
            [() => permit.CheckUrlAsync(user, "GET", "/", "acme", large, Stop)] = 2,
            [() => permit.BulkCheckAsync([new(user, "read", resource)], large, Stop)] = 4,
            [() => permit.GetAuthorizedUsersAsync("read", resource, large, Stop)] = 3,
            [() => permit.GetUserTenantsAsync(user, large, Stop)] = 2,
            [() => permit.GetUserPermissionsAsync(new(user) { Context = large }, Stop)] = 2,
            [() => permit.AuthZen.EvaluateAsync(evaluation, Stop)] = 3,
            [() => permit.AuthZen.BulkEvaluateAsync([evaluation], Stop)] = 3,
        };
        foreach (var (ask, count) in questions)
        {
            await Assert.ThrowsAsync<PermitUnauthorizedException>(ask);
            var body = server.Requests[^1].Body;
            Assert.Equal(count, body.Split("\"amount\":79228162514264337593543950335").Length - 1);
        }
    }

    [Fact]
    public async Task A_later_change_has_no_effect_on_a_question()
    {
        using var server = new RawServer(RawServer.Status(200, Allowed));
        var shared = new Dictionary<string, object?> { ["list"] = new List<int> { 1 } };
        using var permit = Calls.ClientOf(server, options => options.Context = shared);
        ((List<int>)shared["list"]!).Add(2);
        shared["later"] = true;
        List<string> tenants = ["acme"];
        var query = new UserPermissionsQuery("u") { Tenants = tenants };
        tenants.Add("other");
        Assert.True(await permit.CheckAsync("u", "read", "document", null, Stop));
        Assert.Contains("\"context\":{\"list\":[1]}}", server.Requests[0].Body);
        Assert.Equal(["acme"], query.Tenants);
    }

    [Fact]
    public async Task A_context_can_be_deep()
    {
        object value = "end";
        for (var level = 0; level < 150; level++)
        {
            value = new[] { value };
        }
        var context = new Dictionary<string, object?> { ["deep"] = value };
        var body = await BodyOfAsync(permit =>
            permit.CheckAsync("u", "read", "document", context, Stop)
        );
        Assert.Contains($"{new('[', 150)}\"end\"{new(']', 150)}", body, StringComparison.Ordinal);
    }

    [Fact]
    public void Shows_no_personal_data_in_a_log()
    {
        var values = new Dictionary<string, object?> { ["note"] = "canary" };
        var user = new User("u")
        {
            Email = "canary@example.com",
            FirstName = "canary",
            LastName = "canary",
            Attributes = values,
        };
        var resource = new Resource("document")
        {
            Key = "a",
            Tenant = "acme",
            Attributes = values,
            Context = values,
        };
        const string UserText =
            "User { Key = u, Email = [REDACTED], FirstName = [REDACTED], LastName = [REDACTED],"
            + " Attributes = [REDACTED] }";
        const string ResourceText =
            "Resource { Type = document, Key = a, Tenant = acme, Attributes = [REDACTED],"
            + " Context = [REDACTED] }";
        Assert.Equal(UserText, user.ToString());
        Assert.Equal(ResourceText, resource.ToString());
        Assert.Equal(
            $"CheckRequest {{ User = {UserText}, Action = read, Resource = {ResourceText},"
                + " Context = [REDACTED] }",
            new CheckRequest(user, "read", resource) { Context = values }.ToString()
        );
        var query = new UserPermissionsQuery("u")
        {
            Tenants = ["acme"],
            Resources = ["document:a"],
            ResourceTypes = ["folder"],
            Context = values,
        };
        Assert.Equal(
            "UserPermissionsQuery { User = User { Key = u }, Tenants = [acme],"
                + " Resources = [document:a], ResourceTypes = [folder], Context = [REDACTED] }",
            query.ToString()
        );
    }

    [Theory]
    [InlineData("https://a.example/?token=canary", "https://a.example/?token=canary")]
    [InlineData("https://a.example/?token=canary", "/?token=canary")]
    [InlineData("https://a.example?token=canary", "?token=canary")]
    [InlineData("a.example?token=canary", "?token=canary")]
    [InlineData("https://a.example/made-up/canary#top", "/made-up/canary")]
    [InlineData("a.example/run?token=canary#top", "/run?token=canary")]
    [InlineData("https://a.example/made%2Fup%2Fcanary%20key", "/made/up/canary key")]
    [InlineData("https://a.example/made%2Fup%2Fcanary%20key", "/made/up/canary%20key")]
    [InlineData("https://a.example/made%2Fup%2Fcanary", "/made%252Fup%252Fcanary")]
    [InlineData("https://a.example/%7Emade-up/canary", "/~made-up/canary")]
    [InlineData("https://a.example/run?p=%2Fup&sig=canary", "/run?p=/up&sig=canary")]
    [InlineData("https://a.example/run?token=canary#top", "token=canary")]
    [InlineData("https://a.example/run#token=canary", "/run#token=canary")]
    [InlineData("https://a.example/run#token=canary", "token=canary")]
    [InlineData("https://ann:canary-word@a.example/run", "ann:canary-word")]
    [InlineData("https://ann:canary-word@a.example/run", "canary-word")]
    [InlineData("https://ann:canary%40word@a.example/run", "canary@word")]
    [InlineData("https://ann:canary@word@a.example/run", "canary@word")]
    [InlineData("https://ann:canary:word@a.example/run", "canary:word")]
    [InlineData("https://ann:@canary-word@a.example/run", "@canary-word")]
    [InlineData("https://canary-word:@a.example/run", "canary-word")]
    [InlineData("https://canary-word@a.example", "canary-word")]
    [InlineData("ann:canary-word@a.example/run", "canary-word")]
    public async Task An_error_does_not_show_the_url_of_a_check(string url, string repeated)
    {
        var body = $$"""{"detail":"cannot parse {{repeated}} here"}""";
        using var server = new RawServer(RawServer.Status(422, body));
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<PermitValidationException>(() =>
            permit.CheckUrlAsync("u", "GET", url, "acme", null, Stop)
        );
        Assert.Contains("cannot parse [REDACTED] here", error.ToString());
        Assert.DoesNotContain("canary", error.ToString());
    }

    private static Dictionary<string, object?> Json(string text) =>
        JsonSerializer.Deserialize<Dictionary<string, object?>>(text)!;

    /// <summary>Compares the values and the order of the fields, and not the spaces.</summary>
    private static void AssertJson(string expected, string body) =>
        Assert.Equal(
            JsonNode.Parse(expected)!.ToJsonString(),
            JsonNode.Parse(body)!.ToJsonString()
        );

    private static async Task<string> BodyOfAsync(
        Func<Permit, Task> ask,
        string reply = Allowed,
        Action<PermitClientOptions>? change = null
    )
    {
        using var server = new RawServer(RawServer.Status(200, reply));
        using var permit = Calls.ClientOf(server, options => change?.Invoke(options));
        await ask(permit);
        return Assert.Single(server.Requests).Body;
    }
}
