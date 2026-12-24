using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using PermitSDK;

namespace PermitTests;

public class AuthZenServiceTests
{
    private const string AdaJson = """{"type":"user","id":"ada"}""";
    private const string DocumentJson = """{"type":"document","id":"a"}""";
    private const string Question =
        $$"""{"subject":{{AdaJson}},"action":{"name":"read"},"resource":{{DocumentJson}}}""";
    private const string NoResults = """{"results":[],"page":{}}""";

    private static readonly AuthZenSubject Ada = new("user", "ada");
    private static readonly AuthZenResource Document = new("document") { Id = "a" };
    private static readonly AuthZenEvaluation Read = new(Ada, "read", Document);

    private static readonly Dictionary<
        string,
        Func<AuthZenService, CancellationToken, Task>
    > Searches = new()
    {
        ["subject"] = (authZen, stop) =>
            authZen.SearchSubjectsAsync("user", "read", Document, null, stop),
        ["resource"] = (authZen, stop) =>
            authZen.SearchResourcesAsync(Ada, "read", "document", null, stop),
        ["action"] = (authZen, stop) => authZen.SearchActionsAsync(Ada, Document, null, stop),
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public static TheoryData<string> Kinds => [.. Searches.Keys];

    /// <summary>Replies that hold no decision, or more than one.</summary>
    public static TheoryData<string> NoDecisions =>
        [
            "{}",
            "null",
            "true",
            "[]",
            """{"decision":null}""",
            """{"decision":"true"}""",
            """{"decision":1}""",
            """{"decision":[true]}""",
            """{"decision":{"decision":true}}""",
            """{"Decision":true}""",
            """{"allow":true}""",
            """{"decision":false,"decision":true}""",
            """{"decision":true,"context":[]}""",
        ];

    [Fact]
    public async Task Reads_the_metadata()
    {
        const string Body = """
            {
              "policy_decision_point": "http://pdp",
              "access_evaluation_endpoint": "http://pdp/1",
              "access_evaluations_endpoint": "http://pdp/2",
              "search_subject_endpoint": "http://pdp/3",
              "search_action_endpoint": "http://pdp/4",
              "search_resource_endpoint": "http://pdp/5",
              "new": 1
            }
            """;
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        var metadata = await permit.AuthZen.GetMetadataAsync(Stop);
        Assert.Equal(
            "GET /.well-known/authzen-configuration HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
        Assert.Equal(
            new AuthZenMetadata
            {
                PolicyDecisionPoint = "http://pdp",
                AccessEvaluationEndpoint = "http://pdp/1",
                AccessEvaluationsEndpoint = "http://pdp/2",
                SearchSubjectEndpoint = "http://pdp/3",
                SearchActionEndpoint = "http://pdp/4",
                SearchResourceEndpoint = "http://pdp/5",
            },
            metadata
        );
        Assert.Equal(
            "AuthZenMetadata { PolicyDecisionPoint = http://pdp,"
                + " AccessEvaluationEndpoint = http://pdp/1,"
                + " AccessEvaluationsEndpoint = http://pdp/2,"
                + " SearchSubjectEndpoint = http://pdp/3,"
                + " SearchActionEndpoint = http://pdp/4,"
                + " SearchResourceEndpoint = http://pdp/5 }",
            metadata.ToString()
        );
    }

    [Fact]
    public async Task Returns_the_decision_with_its_context()
    {
        const string Allowed = """{"decision":true,"context":{"reason":"role"},"new":1}""";
        using var server = new RawServer(
            RawServer.Status(200, Allowed),
            RawServer.Status(200, """{"decision":false,"context":null}""")
        );
        using var permit = Calls.ClientOf(server);
        var allowed = await permit.AuthZen.EvaluateAsync(Read, Stop);
        Assert.True(allowed.Decision);
        Assert.Equal("role", allowed.Context["reason"].GetString());
        var denied = await permit.AuthZen.EvaluateAsync(Read, Stop);
        Assert.False(denied.Decision);
        Assert.Empty(denied.Context);
        Assert.Equal("POST /access/v1/evaluation HTTP/1.1", server.Requests[0].Line);
        Assert.Equal(Question, server.Requests[0].Body);
    }

    [Theory]
    [MemberData(nameof(NoDecisions))]
    public async Task A_reply_without_a_decision_throws(string body)
    {
        using var server = new RawServer(
            RawServer.Status(200, body),
            RawServer.Status(200, $$"""{"evaluations":[{"decision":true},{{body}}]}""")
        );
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.AuthZen.EvaluateAsync(Read, Stop)
        );
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.AuthZen.BulkEvaluateAsync([Read, Read], Stop)
        );
        Assert.Equal(2, server.Requests.Count);
    }

    [Fact]
    public async Task Returns_the_decisions_in_order()
    {
        const string Body = """{"evaluations":[{"decision":false},{"decision":true}]}""";
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        var decisions = await permit.AuthZen.BulkEvaluateAsync([Read, Read], Stop);
        Assert.Equal([false, true], decisions.Select(decision => decision.Decision));
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST /access/v1/evaluations HTTP/1.1", request.Line);
        Assert.Equal($$"""{"evaluations":[{{Question}},{{Question}}]}""", request.Body);
    }

    [Theory]
    [InlineData("""{"evaluations":[]}""", "has 0 decisions for 2 evaluations")]
    [InlineData("""{"evaluations":[{"decision":true}]}""", "has 1 decisions for 2 evaluations")]
    [InlineData(
        """{"evaluations":[{"decision":true},{"decision":true},{"decision":true}]}""",
        "has 3 decisions for 2 evaluations"
    )]
    [InlineData("""{"evaluations":null}""", "AuthZenDecisions.evaluations is null")]
    [InlineData("""{"decision":true}""", "AuthZenDecisions.evaluations is missing")]
    public async Task Decisions_that_do_not_match_the_questions_throw(string body, string problem)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.AuthZen.BulkEvaluateAsync([Read, Read], Stop)
        );
        Assert.Contains(problem, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_evaluations_need_no_request()
    {
        using var server = new RawServer(RawServer.Status(500));
        using var permit = Calls.ClientOf(server);
        Assert.Empty(await permit.AuthZen.BulkEvaluateAsync([], Stop));
        Assert.Equal(0, server.Connections);
        permit.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            permit.AuthZen.BulkEvaluateAsync([], Stop)
        );
    }

    /// <summary>AuthZEN has no field for the tenant, so it is a property of the resource.</summary>
    [Fact]
    public async Task Sends_the_tenant_and_the_properties()
    {
        var subject = Ada with { Properties = Json("""{"email":"ada@example.com","age":36}""") };
        var resource = Document with
        {
            Tenant = "acme",
            Properties = Json("""{"private":false,"owner":null}"""),
        };
        var evaluation = new AuthZenEvaluation(subject, "read", resource)
        {
            Context = Json("""{"channel":"web"}"""),
        };
        using var server = new RawServer(RawServer.Status(200, """{"decision":true}"""));
        using var permit = Calls.ClientOf(server);
        await permit.AuthZen.EvaluateAsync(evaluation, Stop);
        AssertJson(
            """
            {
              "subject": {
                "type": "user",
                "id": "ada",
                "properties": {"email": "ada@example.com", "age": 36}
              },
              "action": {"name": "read"},
              "resource": {
                "type": "document",
                "id": "a",
                "properties": {"tenant": "acme", "private": false, "owner": null}
              },
              "context": {"channel": "web"}
            }
            """,
            Assert.Single(server.Requests).Body
        );
    }

    [Fact]
    public async Task Sends_the_context_of_the_client_but_not_its_tenant()
    {
        using var server = new RawServer(RawServer.Status(401));
        using var client = Calls.ClientOf(server, options =>
        {
            options.Context = Json("""{"both":{"a":1,"b":1}}""");
            options.DefaultTenant = "main";
        });
        using var permit = client.WithTimeout(TimeSpan.FromSeconds(20));
        var own = Json("""{"both":{"b":2}}""");
        var authZen = permit.AuthZen;
        Func<Task>[] questions =
        [
            () => authZen.EvaluateAsync(Read with { Context = own }, Stop),
            () => authZen.SearchSubjectsAsync("user", "read", Document, own, Stop),
            () => authZen.SearchResourcesAsync(Ada, "read", "document", own, Stop),
            () => authZen.SearchActionsAsync(Ada, Document, own, Stop),
            () => authZen.BulkEvaluateAsync([Read with { Context = own }], Stop),
        ];
        foreach (var ask in questions)
        {
            await Assert.ThrowsAsync<PermitUnauthorizedException>(ask);
        }
        Assert.All(server.Requests, request =>
        {
            Assert.Contains("\"context\":{\"both\":{\"a\":1,\"b\":2}}}", request.Body);
            Assert.DoesNotContain("main", request.Body, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task Finds_subjects()
    {
        const string Body = """
            {
              "results": [
                {"type": "user", "id": "b", "properties": {"age": 36}, "new": 1},
                {"type": "user", "id": "a", "properties": null}
              ],
              "page": {}
            }
            """;
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        var resource = Document with { Tenant = "acme" };
        var found = await permit.AuthZen.SearchSubjectsAsync("user", "read", resource, null, Stop);
        Assert.Equal([("user", "b"), ("user", "a")], found.Select(item => (item.Type, item.Id)));
        Assert.Equal(36, ((JsonElement)found[0].Properties["age"]!).GetInt32());
        Assert.Empty(found[1].Properties);
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST /access/v1/search/subject HTTP/1.1", request.Line);
        AssertJson(
            """
            {
              "subject": {"type": "user"},
              "action": {"name": "read"},
              "resource": {"type": "document", "id": "a", "properties": {"tenant": "acme"}}
            }
            """,
            request.Body
        );
    }

    [Fact]
    public async Task Finds_resources()
    {
        const string TypeOnly = """{"type":"document"}""";
        const string Body = $$"""{"results":[{{DocumentJson}}],"page":null}""";
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        var found = await permit.AuthZen.SearchResourcesAsync(Ada, "read", "document", null, Stop);
        Assert.Equal(Document, Assert.Single(found));
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST /access/v1/search/resource HTTP/1.1", request.Line);
        Assert.Equal(
            $$"""{"subject":{{AdaJson}},"action":{"name":"read"},"resource":{{TypeOnly}}}""",
            request.Body
        );
    }

    [Fact]
    public async Task Finds_actions()
    {
        const string Body = """{"results":[{"name":"document:read"},{"name":"document:edit"}]}""";
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        var found = await permit.AuthZen.SearchActionsAsync(Ada, new("document"), null, Stop);
        Assert.Equal(["document:read", "document:edit"], found);
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST /access/v1/search/action HTTP/1.1", request.Line);
        Assert.Equal(
            $$$"""{"subject":{{{AdaJson}}},"resource":{"type":"document"}}""",
            request.Body
        );
    }

    /// <summary>The PDP would take a stored attribute of this name for the tenant.</summary>
    [Theory]
    [InlineData("\"globex\"")]
    [InlineData("null")]
    [InlineData("""{"key":"globex"}""")]
    public async Task A_found_resource_has_no_tenant(string attribute)
    {
        const string Stored = """{"type":"document","id":"a","properties":{"title":"T",TENANT}}""";
        var result = Stored.Replace("TENANT", $"\"tenant\":{attribute}", StringComparison.Ordinal);
        using var server = new RawServer(
            RawServer.Status(200, $$"""{"results":[{{result}}]}"""),
            RawServer.Status(200, """{"decision":true}""")
        );
        using var permit = Calls.ClientOf(server);
        var results = await permit.AuthZen.SearchResourcesAsync(
            Ada,
            "read",
            "document",
            null,
            Stop
        );
        var found = Assert.Single(results);
        Assert.Null(found.Tenant);
        Assert.Equal(["title"], found.Properties.Keys);

        await permit.AuthZen.EvaluateAsync(new(Ada, "read", found), Stop);
        var inAcme = found with { Tenant = "acme" };
        await permit.AuthZen.EvaluateAsync(new(Ada, "read", inAcme), Stop);
        var plain = inAcme with { Properties = new Dictionary<string, object?>() };
        await permit.AuthZen.EvaluateAsync(new(Ada, "read", plain), Stop);
        Assert.Equal(
            ["""{"title":"T"}""", """{"tenant":"acme","title":"T"}""", """{"tenant":"acme"}"""],
            server
                .Requests.Skip(1)
                .Select(request =>
                    JsonNode.Parse(request.Body)!["resource"]!["properties"]!.ToJsonString()
                )
        );
    }

    [Fact]
    public void Refuses_the_tenant_as_a_property()
    {
        var error = Assert.Throws<ArgumentException>("Properties", () =>
            Document with
            {
                Tenant = "acme",
                Properties = Json("""{"tenant":"globex"}"""),
            }
        );
        Assert.StartsWith(
            "Leave out the property tenant, and name the tenant with Tenant.",
            error.Message,
            StringComparison.Ordinal
        );
        var others = Json("""{"Tenant":"a","owner":{"tenant":"b"}}""");
        Assert.Equal(others, (Document with { Properties = others }).Properties);
    }

    [Fact]
    public void A_later_change_of_the_properties_has_no_effect()
    {
        var properties = Json("""{"title":"T"}""");
        var resource = Document with { Properties = properties };
        var subject = Ada with { Properties = properties };
        properties["tenant"] = "globex";
        Assert.Equal(["title"], resource.Properties.Keys);
        Assert.Equal(["title"], subject.Properties.Keys);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task A_search_reads_every_page(string kind)
    {
        using var server = new RawServer(
            RawServer.Status(200, """{"results":[],"page":{"next_token":"t1"}}"""),
            RawServer.Status(200, """{"results":[],"page":{"next_token":"t2","new":1}}"""),
            RawServer.Status(200, """{"results":[],"page":{"next_token":""}}""")
        );
        using var permit = Calls.ClientOf(server);
        await Searches[kind](permit.AuthZen, Stop);
        var bodies = server.Requests.Select(request => request.Body).ToArray();
        Assert.Equal(3, bodies.Length);
        Assert.DoesNotContain("page", bodies[0], StringComparison.Ordinal);
        Assert.Equal(bodies[0][..^1] + ",\"page\":{\"next_token\":\"t1\"}}", bodies[1]);
        Assert.Equal(bodies[0][..^1] + ",\"page\":{\"next_token\":\"t2\"}}", bodies[2]);
    }

    [Fact]
    public async Task A_search_returns_the_results_of_all_pages_in_order()
    {
        using var server = new RawServer(
            RawServer.Status(200, """{"results":[{"name":"b"}],"page":{"next_token":"t"}}"""),
            RawServer.Status(200, """{"results":[{"name":"a"}],"page":{"next_token":null}}""")
        );
        using var permit = Calls.ClientOf(server);
        Assert.Equal(
            ["b", "a"],
            await permit.AuthZen.SearchActionsAsync(Ada, Document, null, Stop)
        );
    }

    [Fact]
    public async Task A_search_whose_pages_go_in_a_circle_throws()
    {
        const string Page = """{"results":[{"name":"a"}],"page":{"next_token":"NEXT"}}""";
        var first = RawServer.Status(200, Page.Replace("NEXT", "t1", StringComparison.Ordinal));
        var second = RawServer.Status(200, Page.Replace("NEXT", "t2", StringComparison.Ordinal));
        using var server = new RawServer(first, second, first);
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.AuthZen.SearchActionsAsync(Ada, Document, null, Stop)
        );
        Assert.Contains(
            "the reply names a next page that it named before",
            error.Message,
            StringComparison.Ordinal
        );
        Assert.Equal(3, server.Requests.Count);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task One_time_limit_covers_all_pages(string kind)
    {
        using var server = EndlessPages(() => { });
        using var client = Calls.ClientOf(server);
        using var permit = client.WithTimeout(TimeSpan.FromMilliseconds(500));
        var error = await Assert.ThrowsAsync<PermitTimeoutException>(() =>
            Searches[kind](permit.AuthZen, Stop)
        );
        Assert.Contains(" within 500 ms.", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_caller_can_cancel_a_search()
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Stop);
        using var server = EndlessPages(stop.Cancel);
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Searches["action"](permit.AuthZen, stop.Token)
        );
        Assert.Equal(stop.Token, error.CancellationToken);
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Disposing_the_client_ends_a_search()
    {
        List<Permit> clients = [];
        using var server = EndlessPages(() => clients.ForEach(client => client.Dispose()));
        using var permit = Calls.ClientOf(server);
        clients.Add(permit);
        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            Searches["action"](permit.AuthZen, Stop)
        );
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("""{"results":null}""")]
    [InlineData("""{"results":{}}""")]
    [InlineData("""{"results":[null]}""")]
    [InlineData("""{"results":[{}]}""")]
    [InlineData("""{"results":[{"type":"document"}]}""")]
    [InlineData("""{"results":[{"id":"a"}]}""")]
    [InlineData("""{"results":[{"type":"document","id":" "}]}""")]
    [InlineData("""{"results":[{"type":"","id":"a"}]}""")]
    [InlineData("""{"results":[{"name":null}]}""")]
    [InlineData("""{"results":["document:read"]}""")]
    [InlineData("""{"results":[],"page":[]}""")]
    [InlineData("""{"results":[],"page":{"next_token":7}}""")]
    public async Task Another_reply_to_a_search_throws(string body)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        foreach (var search in Searches.Values)
        {
            await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
                search(permit.AuthZen, Stop)
            );
        }
    }

    [Fact]
    public async Task An_error_names_the_field_of_a_reply_that_is_wrong()
    {
        (
            string Body,
            string Problem,
            Func<AuthZenService, CancellationToken, Task> Ask
        )[] replies =
        [
            ("{}", "AuthZenMetadata.policy_decision_point is missing", (authZen, stop) =>
                authZen.GetMetadataAsync(stop)
            ),
            ("{}", "AuthZenDecision.decision is missing", (authZen, stop) =>
                authZen.EvaluateAsync(Read, stop)
            ),
            ("{}", "AuthZenResults.results is missing", Searches["subject"]),
            ("""{"results":[{}]}""", "AuthZenSubject.type is missing", Searches["subject"]),
            ("""{"results":[{}]}""", "AuthZenResource.type is missing", Searches["resource"]),
            ("""{"results":[{}]}""", "AuthZenAction.name is missing", Searches["action"]),
            (
                """{"results":[],"page":{"next_token":7}}""",
                "AuthZenPage.next_token must be a text",
                Searches["action"]
            ),
        ];
        using var server = new RawServer([
            .. replies.Select(reply => RawServer.Status(200, reply.Body)),
        ]);
        using var permit = Calls.ClientOf(server);
        foreach (var (_, problem, ask) in replies)
        {
            var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
                ask(permit.AuthZen, Stop)
            );
            Assert.Contains($": {problem}", error.Message, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\n")]
    public async Task Refuses_a_blank_key(string blank)
    {
        using var server = new RawServer(RawServer.Status(200, NoResults));
        using var permit = Calls.ClientOf(server);
        var authZen = permit.AuthZen;
        Dictionary<string, Action> refused = new()
        {
            ["type"] = () => _ = new AuthZenSubject(blank, "ada"),
            ["id"] = () => _ = new AuthZenSubject("user", blank),
            ["Id"] = () => _ = new AuthZenResource("document") { Id = blank },
            ["Tenant"] = () => _ = new AuthZenResource("document") { Tenant = blank },
            ["action"] = () => _ = new AuthZenEvaluation(Ada, blank, Document),
        };
        foreach (var (name, act) in refused)
        {
            Assert.Throws<ArgumentException>(name, act);
        }
        Assert.Throws<ArgumentException>("type", () => new AuthZenResource(blank));
        await Assert.ThrowsAsync<ArgumentException>("subjectType", () =>
            authZen.SearchSubjectsAsync(blank, "read", Document, null, Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>("action", () =>
            authZen.SearchSubjectsAsync("user", blank, Document, null, Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>("action", () =>
            authZen.SearchResourcesAsync(Ada, blank, "document", null, Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>("resourceType", () =>
            authZen.SearchResourcesAsync(Ada, "read", blank, null, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Refuses_an_object_in_place_of_a_type()
    {
        using var server = new RawServer(RawServer.Status(200, NoResults));
        using var permit = Calls.ClientOf(server);
        var inResource = Assert.Throws<ArgumentException>("type", () =>
            new AuthZenResource("document:a")
        );
        Assert.StartsWith(
            "A resource type has no colon. Set Id to name an object of the type.",
            inResource.Message,
            StringComparison.Ordinal
        );
        var inSearch = await Assert.ThrowsAsync<ArgumentException>("resourceType", () =>
            permit.AuthZen.SearchResourcesAsync(Ada, "read", "document:a", null, Stop)
        );
        Assert.StartsWith(
            "A resource type has no colon. The search finds the objects of a whole type.",
            inSearch.Message,
            StringComparison.Ordinal
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Refuses_null()
    {
        using var server = new RawServer(RawServer.Status(200, NoResults));
        using var permit = Calls.ClientOf(server);
        var authZen = permit.AuthZen;
        Assert.Throws<ArgumentNullException>("subject", () =>
            new AuthZenEvaluation(null!, "read", Document)
        );
        Assert.Throws<ArgumentNullException>("resource", () =>
            new AuthZenEvaluation(Ada, "read", null!)
        );
        Assert.Throws<ArgumentNullException>("Id", () => Document with { Id = null! });
        Assert.Throws<ArgumentNullException>("Tenant", () => Document with { Tenant = null! });
        Assert.Throws<ArgumentNullException>("Properties", () =>
            Document with
            {
                Properties = null!,
            }
        );
        Assert.Throws<ArgumentNullException>("Properties", () => Ada with { Properties = null! });
        (string Name, Func<Task> Ask)[] refused =
        [
            ("evaluation", () => authZen.EvaluateAsync(null!, Stop)),
            ("evaluations", () => authZen.BulkEvaluateAsync(null!, Stop)),
            ("resource", () => authZen.SearchSubjectsAsync("user", "read", null!, null, Stop)),
            ("subject", () => authZen.SearchResourcesAsync(null!, "read", "d", null, Stop)),
            ("subject", () => authZen.SearchActionsAsync(null!, Document, null, Stop)),
            ("resource", () => authZen.SearchActionsAsync(Ada, null!, null, Stop)),
        ];
        foreach (var (name, ask) in refused)
        {
            await Assert.ThrowsAsync<ArgumentNullException>(name, ask);
        }
        await Assert.ThrowsAsync<ArgumentException>("evaluations", () =>
            authZen.BulkEvaluateAsync([null!], Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Refuses_a_value_that_json_does_not_have()
    {
        using var server = new RawServer(RawServer.Status(200, NoResults));
        using var permit = Calls.ClientOf(server);
        var wrong = new Dictionary<string, object?> { ["at"] = DateTime.UnixEpoch };
        var subject = Ada with { Properties = wrong };
        var resource = Document with { Properties = wrong };
        (string Place, Func<Task> Ask)[] refused =
        [
            ("AuthZenSubject.properties", () =>
                permit.AuthZen.EvaluateAsync(new(subject, "read", Document), Stop)
            ),
            ("AuthZenResource.properties", () =>
                permit.AuthZen.SearchActionsAsync(Ada, resource, null, Stop)
            ),
            ("Request.context", () =>
                permit.AuthZen.SearchActionsAsync(Ada, Document, wrong, Stop)
            ),
            ("AuthZenAction.name", () =>
                permit.AuthZen.EvaluateAsync(new(Ada, "\ud800", Document), Stop)
            ),
            ("AuthZenType.type", () =>
                permit.AuthZen.SearchSubjectsAsync("\ud800", "read", Document, null, Stop)
            ),
        ];
        foreach (var (place, ask) in refused)
        {
            var error = await Assert.ThrowsAsync<ArgumentException>(ask);
            Assert.StartsWith(place, error.Message, StringComparison.Ordinal);
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Shows_no_properties_in_a_log()
    {
        var values = Json("""{"note":"canary"}""");
        const string Reply = """{"decision":true,"context":{"note":"canary"}}""";
        using var server = new RawServer(RawServer.Status(200, Reply));
        using var permit = Calls.ClientOf(server);
        var evaluation = new AuthZenEvaluation(
            Ada with
            {
                Properties = values,
            },
            "read",
            Document with
            {
                Tenant = "acme",
                Properties = values,
            }
        )
        {
            Context = values,
        };
        Assert.Equal(
            "AuthZenEvaluation {"
                + " Subject = AuthZenSubject { Type = user, Id = ada, Properties = [REDACTED] },"
                + " Action = read,"
                + " Resource = AuthZenResource { Type = document, Id = a, Tenant = acme,"
                + " Properties = [REDACTED] }, Context = [REDACTED] }",
            evaluation.ToString()
        );
        var decision = await permit.AuthZen.EvaluateAsync(evaluation, Stop);
        Assert.Equal(
            "AuthZenDecision { Decision = True, Context = [REDACTED] }",
            decision.ToString()
        );
    }

    /// <summary>Starts a server for which every page has a next one.</summary>
    /// <param name="beforeReply">What to do before each reply.</param>
    private static RawServer EndlessPages(Action beforeReply)
    {
        var pages = 0;
        return new RawServer(
            (request, connection, stopped) =>
            {
                beforeReply();
                var token = Interlocked.Increment(ref pages).ToString(CultureInfo.InvariantCulture);
                var body = $$$"""{"results":[],"page":{"next_token":"{{{token}}}"}}""";
                return RawServer.Status(200, body)(request, connection, stopped);
            }
        );
    }

    private static Dictionary<string, object?> Json(string text) =>
        JsonSerializer.Deserialize<Dictionary<string, object?>>(text)!;

    /// <summary>Compares the values and the order of the fields, and not the spaces.</summary>
    private static void AssertJson(string expected, string body) =>
        Assert.Equal(
            JsonNode.Parse(expected)!.ToJsonString(),
            JsonNode.Parse(body)!.ToJsonString()
        );
}
