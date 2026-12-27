using System.Text.Json;
using System.Text.Json.Nodes;
using PermitSDK;

namespace PermitTests;

/// <summary>
/// What each reply of the PDP means. Only <c>true</c> allows and only <c>false</c> denies. Anything
/// else throws, so that an error never looks like a decision.
/// </summary>
public class DecisionTests
{
    private const string Tenant = """{"key":"acme","attributes":{"tier":3}}""";

    private static readonly Dictionary<string, Func<Permit, CancellationToken, Task>> Questions =
        new()
        {
            ["POST /allowed"] = (permit, stop) =>
                permit.CheckAsync("u", "read", "document:report-7", cancellationToken: stop),
            ["POST /allowed/bulk"] = (permit, stop) =>
                permit.BulkCheckAsync(
                    [new("u", "read", "document:report-7")],
                    cancellationToken: stop
                ),
            ["POST /allowed/all-tenants"] = (permit, stop) =>
                permit.CheckInAllTenantsAsync("u", "read", "document", cancellationToken: stop),
            ["POST /allowed_url"] = (permit, stop) =>
                permit.CheckUrlAsync(
                    "u",
                    "GET",
                    "https://app.example.com/documents/7",
                    "acme",
                    cancellationToken: stop
                ),
            ["POST /authorized_users"] = (permit, stop) =>
                permit.GetAuthorizedUsersAsync("read", "document", cancellationToken: stop),
            ["GET /local/role_assignments"] = (permit, stop) =>
                permit.ListLocalRoleAssignmentsAsync(cancellationToken: stop),
            ["POST /user-permissions"] = (permit, stop) =>
                permit.GetUserPermissionsAsync(new("u"), stop),
            ["POST /user-tenants"] = (permit, stop) =>
                permit.GetUserTenantsAsync("u", cancellationToken: stop),
        };

    /// <summary>A good reply to each question.</summary>
    private static readonly Dictionary<string, string> Replies = new()
    {
        ["POST /allowed"] = """{"allow":true}""",
        ["POST /allowed/bulk"] = """{"allow":[{"allow":true}]}""",
        ["POST /allowed/all-tenants"] = """{"allowed_tenants":[]}""",
        ["POST /allowed_url"] = """{"allow":true}""",
        ["POST /authorized_users"] = """{"resource":"document:*","tenant":"default","users":{}}""",
        ["GET /local/role_assignments"] = "[]",
        ["POST /user-permissions"] = "{}",
        ["POST /user-tenants"] = "[]",
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public static TheoryData<string> Routes => [.. Questions.Keys];

    /// <summary>Replies that hold no decision, or more than one.</summary>
    public static TheoryData<string> NoDecisions =>
        [
            "{}",
            """{"allow":null}""",
            """{"allow":"true"}""",
            """{"allow":"false"}""",
            """{"allow":1}""",
            """{"allow":0}""",
            """{"allow":{"allow":true}}""",
            """{"allow":[true]}""",
            """{"Allow":true}""",
            """{"result":true}""",
            """{"result":{"allow":true}}""",
            """{"allow":false,"allow":true}""",
            """[{"allow":true}]""",
            "true",
        ];

    /// <summary>Bodies that are no reply to any question.</summary>
    public static TheoryData<string> NoReplies =>
        ["", "null", "\"\"", "<html></html>", "{\"allow\":true", "{\"allow\":true} {}"];

    [Theory]
    [InlineData("""{"allow":true}""", true)]
    [InlineData("""{"allow":false}""", false)]
    [InlineData("""{"allow":true,"result":false,"debug":{"allow":false},"query":null}""", true)]
    [InlineData("""{"result":true,"debug":{"allow":true},"allow":false}""", false)]
    public async Task A_check_reads_only_the_field_allow(string body, bool expected)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        Assert.Equal(expected, await permit.CheckAsync("u", "read", "document", null, Stop));
        Assert.Equal(expected, await permit.CheckUrlAsync("u", "GET", "/", "acme", null, Stop));
    }

    [Theory]
    [MemberData(nameof(NoDecisions))]
    public async Task A_reply_without_a_decision_throws(string body)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.CheckAsync("u", "read", "document", null, Stop)
        );
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.CheckUrlAsync("u", "GET", "/", "acme", null, Stop)
        );
        Assert.Equal(2, server.Requests.Count);
    }

    [Theory]
    [MemberData(nameof(NoDecisions))]
    public async Task One_wrong_decision_makes_a_bulk_check_throw(string decision)
    {
        var body = $$"""{"allow":[{"allow":true},{{decision}}]}""";
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.BulkCheckAsync(Checks(2), null, Stop)
        );
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() => FilterAsync(permit, 2));
    }

    [Fact]
    public async Task A_bulk_check_returns_the_decisions_in_order()
    {
        const string Body =
            """{"allow":[{"allow":true},{"allow":false,"result":true},{"allow":true}]}""";
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        Assert.Equal([true, false, true], await permit.BulkCheckAsync(Checks(3), null, Stop));
        Assert.Equal([0, 2], await FilterAsync(permit, 3));
        Assert.Equal(2, server.Requests.Count);
    }

    [Theory]
    [InlineData("""{"allow":[{"allow":true}]}""", "has 1 decisions for 2 checks")]
    [InlineData(
        """{"allow":[{"allow":true},{"allow":true},{"allow":true}]}""",
        "has 3 decisions for 2 checks"
    )]
    [InlineData("""{"allow":[]}""", "has 0 decisions for 2 checks")]
    [InlineData("{}", "BulkDecision.allow is missing")]
    [InlineData("""{"allow":null}""", "BulkDecision.allow is null")]
    [InlineData("""{"allow":true}""", "BulkDecision.allow must be a list")]
    [InlineData("""{"allow":{"0":{"allow":true}}}""", "BulkDecision.allow must be a list")]
    [InlineData("""{"allow":[true,true]}""", "BulkDecision.allow[] must be an object")]
    [InlineData("""[{"allow":true},{"allow":true}]""", "the body must be an object")]
    [InlineData(
        """{"allow":[{"allow":true}],"allow":[{"allow":true},{"allow":true}]}""",
        "the body has an object with the same name twice"
    )]
    public async Task A_bulk_reply_that_does_not_match_the_checks_throws(
        string body,
        string problem
    )
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.BulkCheckAsync(Checks(2), null, Stop)
        );
        Assert.Contains(problem, error.Message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() => FilterAsync(permit, 2));
    }

    [Theory]
    [InlineData("""{"allow":[]}""", true)]
    [InlineData("""{"allow":[{"allow":true}]}""", false)]
    public async Task An_empty_bulk_reply_names_the_version_that_sends_it(string body, bool isEmpty)
    {
        const string Hint =
            "Check the version and the logs of the PDP. A container older than 0.9.0 gives none"
            + " until its policy is loaded";
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.BulkCheckAsync(Checks(2), null, Stop)
        );
        Assert.Equal(isEmpty, error.Message.Contains(Hint, StringComparison.Ordinal));
    }

    [Fact]
    public async Task No_checks_need_no_request()
    {
        using var server = new RawServer(RawServer.Status(500));
        using var permit = Calls.ClientOf(server);
        Assert.Empty(await permit.BulkCheckAsync([], null, Stop));
        Assert.Empty(await FilterAsync(permit, 0));
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task No_checks_still_throw_when_the_call_cannot_be_made()
    {
        using var server = new RawServer(RawServer.Status(500));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            permit.BulkCheckAsync([], null, new CancellationToken(true))
        );
        permit.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            permit.BulkCheckAsync([], null, Stop)
        );
        await Assert.ThrowsAsync<ObjectDisposedException>(() => FilterAsync(permit, 0));
    }

    [Fact]
    public async Task A_check_in_all_tenants_leaves_out_those_that_deny()
    {
        const string Body = $$"""
            {
              "allowed_tenants": [
                {"allow": true, "tenant": {{Tenant}}, "result": false},
                {"allow": false, "tenant": {"key": "denied"}, "result": true},
                {"allow": true, "tenant": {"key": "plain"} }
              ]
            }
            """;
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        var tenants = await permit.CheckInAllTenantsAsync("u", "read", "document", null, Stop);
        Assert.Equal(["acme", "plain"], tenants.Select(tenant => tenant.Key));
        Assert.Equal(3, tenants[0].Attributes["tier"].GetInt32());
        Assert.Empty(tenants[1].Attributes);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"allowed_tenants":null}""")]
    [InlineData("""{"allowed_tenants":{}}""")]
    [InlineData("""{"allowed_tenants":["acme"]}""")]
    [InlineData("""{"allowed_tenants":[{"tenant":{"key":"acme"}}]}""")]
    [InlineData("""{"allowed_tenants":[{"allow":"true","tenant":{"key":"acme"}}]}""")]
    [InlineData("""{"allowed_tenants":[{"allow":null,"tenant":{"key":"acme"}}]}""")]
    [InlineData("""{"allowed_tenants":[{"allow":true}]}""")]
    [InlineData("""{"allowed_tenants":[{"allow":true,"tenant":null}]}""")]
    [InlineData("""{"allowed_tenants":[{"allow":true,"tenant":{}}]}""")]
    [InlineData("""{"allowed_tenants":[{"allow":true,"tenant":{"key":7}}]}""")]
    [InlineData("""{"allowed_tenants":[{"allow":false}]}""")]
    [InlineData("""[{"allow":true,"tenant":{"key":"acme"}}]""")]
    public async Task Another_reply_for_all_tenants_throws(string body)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.CheckInAllTenantsAsync("u", "read", "document", null, Stop)
        );
    }

    [Fact]
    public async Task Returns_the_tenants_of_a_user_in_order()
    {
        const string Body = $$"""[{"key":"b","attributes":null},{{Tenant}}]""";
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        var tenants = await permit.GetUserTenantsAsync("u", null, Stop);
        Assert.Equal(["b", "acme"], tenants.Select(tenant => tenant.Key));
        Assert.Empty(tenants[0].Attributes);
        Assert.Equal(3, tenants[1].Attributes["tier"].GetInt32());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"allowed_tenants":[]}""")]
    [InlineData("""["acme"]""")]
    [InlineData("[null]")]
    [InlineData("""[{"attributes":{}}]""")]
    [InlineData("""[{"key":null}]""")]
    [InlineData("""[{"key":"acme","attributes":[]}]""")]
    public async Task Another_reply_for_the_tenants_of_a_user_throws(string body)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.GetUserTenantsAsync("u", null, Stop)
        );
    }

    [Fact]
    public async Task Returns_the_permissions_of_a_user_by_object()
    {
        const string Body = $$"""
            {
              "__tenant:acme": {
                "tenant": {{Tenant}},
                "permissions": ["document:read"],
                "roles": ["viewer"],
                "new": 1
              },
              "document:report-7": {
                "tenant": {"key": "acme"},
                "resource": {
                  "key": "report-7",
                  "type": "document",
                  "attributes": {"private": true}
                },
                "permissions": []
              }
            }
            """;
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        var found = await permit.GetUserPermissionsAsync(new("u"), Stop);
        Assert.Equal(["__tenant:acme", "document:report-7"], found.Keys.Order());
        var tenant = found["__tenant:acme"];
        Assert.Equal("acme", tenant.Tenant!.Key);
        Assert.Null(tenant.Resource);
        Assert.Equal(["document:read"], tenant.Permissions);
        Assert.Equal(["viewer"], tenant.Roles);
        var document = found["document:report-7"];
        Assert.Equal(("document", "report-7"), (document.Resource!.Type, document.Resource.Key));
        Assert.True(document.Resource.Attributes["private"].GetBoolean());
        Assert.Empty(document.Permissions);
        Assert.Empty(document.Roles);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("""{"acme":null}""")]
    [InlineData("""{"acme":["document:read"]}""")]
    [InlineData("""{"acme":{}}""")]
    [InlineData("""{"acme":{"permissions":null}}""")]
    [InlineData("""{"acme":{"permissions":"document:read"}}""")]
    [InlineData("""{"acme":{"permissions":[1]}}""")]
    [InlineData("""{"acme":{"permissions":[],"roles":"admin"}}""")]
    [InlineData("""{"acme":{"permissions":[],"tenant":{}}}""")]
    [InlineData("""{"acme":{"permissions":[],"resource":{"key":"report-7"}}}""")]
    [InlineData("""{"acme":{"permissions":[],"resource":{"type":"document"}}}""")]
    [InlineData("""{"acme":{"permissions":[]},"acme":{"permissions":["document:read"]}}""")]
    [InlineData("""{"acme":{"permissions":[],"permissions":["document:read"]}}""")]
    [InlineData("""{"acme":{"permissions":["document:read"],"permissions":[]}}""")]
    public async Task Another_reply_for_the_permissions_of_a_user_throws(string body)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.GetUserPermissionsAsync(new("u"), Stop)
        );
    }

    /// <summary>The cloud PDP writes a role in a tenant otherwise than the container.</summary>
    [Theory]
    [InlineData("editor")]
    [InlineData("__tenant#editor")]
    public async Task Returns_the_users_who_may_do_an_action(string tenantRole)
    {
        var body = $$"""
            {
              "resource": "document:report-7",
              "tenant": "acme",
              "users": {
                "ada": [
                  {
                    "user": "ada",
                    "tenant": "acme",
                    "resource": "__tenant:acme",
                    "role": "{{tenantRole}}",
                    "new": 1
                  },
                  {
                    "user": "ada",
                    "tenant": "acme",
                    "resource": "document:report-7",
                    "role": "document#owner"
                  }
                ],
                "nobody": []
              }
            }
            """;
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        var found = await permit.GetAuthorizedUsersAsync("read", "document:report-7", null, Stop);
        Assert.Equal(("document:report-7", "acme"), (found.Resource, found.Tenant));
        var (user, assignments) = Assert.Single(found.Users);
        Assert.Equal("ada", user);
        Assert.Equal(
            [
                new AuthorizedUserAssignment
                {
                    User = "ada",
                    Tenant = "acme",
                    Resource = "__tenant:acme",
                    Role = tenantRole,
                },
                new AuthorizedUserAssignment
                {
                    User = "ada",
                    Tenant = "acme",
                    Resource = "document:report-7",
                    Role = "document#owner",
                },
            ],
            assignments
        );
        Assert.Equal(
            "AuthorizedUsers { Resource = document:report-7, Tenant = acme, Users = {ada: ["
                + "AuthorizedUserAssignment { User = ada, Tenant = acme,"
                + $" Resource = __tenant:acme, Role = {tenantRole} }}, "
                + "AuthorizedUserAssignment { User = ada, Tenant = acme,"
                + " Resource = document:report-7, Role = document#owner }]} }",
            found.ToString()
        );
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""["ada"]""")]
    [InlineData("""{"tenant":"acme","users":{}}""")]
    [InlineData("""{"resource":"document:*","users":{}}""")]
    [InlineData("""{"resource":"document:*","tenant":"acme"}""")]
    [InlineData("""{"resource":"document:*","tenant":"acme","users":null}""")]
    [InlineData("""{"resource":"document:*","tenant":"acme","users":["ada"]}""")]
    [InlineData("""{"resource":"document:*","tenant":"acme","users":{"ada":null}}""")]
    [InlineData("""{"resource":"document:*","tenant":"acme","users":{"ada":true}}""")]
    [InlineData("""{"resource":"document:*","tenant":"acme","users":{"ada":[{}]}}""")]
    [InlineData("""{"resource":"document:*","tenant":"acme","users":{"ada":["editor"]}}""")]
    [InlineData("""{"resource":"document:*","tenant":"acme","users":{"ada":[],"ada":[]}}""")]
    public async Task Another_reply_for_the_authorized_users_throws(string body)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.GetAuthorizedUsersAsync("read", "document", null, Stop)
        );
    }

    [Theory]
    [InlineData("POST /allowed", "{}", "Decision.allow")]
    [InlineData("POST /allowed_url", "{}", "Decision.allow")]
    [InlineData("POST /allowed/bulk", "{}", "BulkDecision.allow")]
    [InlineData("POST /allowed/bulk", """{"allow":[{}]}""", "Decision.allow")]
    [InlineData("POST /allowed/all-tenants", "{}", "AllowedTenants.allowed_tenants")]
    [InlineData(
        "POST /allowed/all-tenants",
        """{"allowed_tenants":[{"tenant":{"key":"acme"}}]}""",
        "TenantDecision.allow"
    )]
    [InlineData(
        "POST /allowed/all-tenants",
        """{"allowed_tenants":[{"allow":true}]}""",
        "TenantDecision.tenant"
    )]
    [InlineData("POST /user-tenants", "[{}]", "TenantDetails.key")]
    [InlineData("POST /user-permissions", """{"acme":{}}""", "ObjectPermissions.permissions")]
    [InlineData("POST /user-permissions", """{"a":{"resource":{}}}""", "ResourceDetails.type")]
    [InlineData(
        "POST /authorized_users",
        """{"resource":"document:*","tenant":"acme"}""",
        "AuthorizedUsers.users"
    )]
    public async Task An_error_names_the_field_that_a_reply_lacks(
        string route,
        string body,
        string field
    )
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            Questions[route](permit, Stop)
        );
        Assert.Contains($": {field} is missing", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("user")]
    [InlineData("tenant")]
    [InlineData("resource")]
    [InlineData("role")]
    public async Task An_assignment_without_a_field_throws(string field)
    {
        var assignment = new JsonObject
        {
            ["user"] = "ada",
            ["tenant"] = "acme",
            ["resource"] = "__tenant:acme",
            ["role"] = "editor",
        };
        assignment.Remove(field);
        var users = $$"""{"ada":[{{assignment.ToJsonString()}}]}""";
        var body = $$"""{"resource":"document:*","tenant":"acme","users":{{users}}}""";
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.GetAuthorizedUsersAsync("read", "document", null, Stop)
        );
        Assert.Contains($"AuthorizedUserAssignment.{field} is missing", error.Message);
    }

    [Fact]
    public async Task Nobody_is_an_answer()
    {
        const string Body = """{"resource":"document:*","tenant":"acme","users":{}}""";
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        var found = await permit.GetAuthorizedUsersAsync("read", "document", null, Stop);
        Assert.Empty(found.Users);
    }

    [Theory]
    [InlineData("""{"allowed_tenants":[]}""", "[]", "{}")]
    public async Task An_empty_reply_is_an_answer(string all, string tenants, string permissions)
    {
        using var server = new RawServer(
            RawServer.Status(200, all),
            RawServer.Status(200, tenants),
            RawServer.Status(200, permissions)
        );
        using var permit = Calls.ClientOf(server);
        Assert.Empty(await permit.CheckInAllTenantsAsync("u", "read", "document", null, Stop));
        Assert.Empty(await permit.GetUserTenantsAsync("u", null, Stop));
        Assert.Empty(await permit.GetUserPermissionsAsync(new("u"), Stop));
    }

    [Theory]
    [MemberData(nameof(NoReplies))]
    public async Task A_body_that_is_no_reply_throws_for_every_question(string body)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        foreach (var ask in Questions.Values)
        {
            await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() => ask(permit, Stop));
        }
    }

    [Theory]
    [InlineData("POST /allowed", """{"allow":true}""")]
    [InlineData("POST /allowed/bulk", """{"allow":[{"allow":true}]}""")]
    [InlineData("POST /user-permissions", """{"acme":{"permissions":["document:read"]}}""")]
    public async Task Nothing_can_follow_a_complete_reply(string route, string reply)
    {
        string[] endings = ["", "\n", "x", "}", ",", "{}", reply];
        using var server = new RawServer([
            .. endings.Select(ending => RawServer.Status(200, reply + ending)),
        ]);
        using var permit = Calls.ClientOf(server);
        foreach (var ending in endings)
        {
            var error = await Record.ExceptionAsync(() => Questions[route](permit, Stop));
            if (string.IsNullOrWhiteSpace(ending))
            {
                Assert.Null(error);
            }
            else
            {
                Assert.IsType<PermitUnexpectedResponseException>(error);
            }
        }
        Assert.Equal(endings.Length, server.Requests.Count);
    }

    [Theory]
    [InlineData(302)]
    [InlineData(400)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(422)]
    [InlineData(500)]
    public async Task An_error_status_throws_even_if_its_body_allows(int status)
    {
        const string Body = """{"allow":true,"allowed_tenants":[]}""";
        using var server = new RawServer(RawServer.Status(status, Body));
        using var permit = Calls.ClientOf(server, options => options.MaxRetries = 0);
        foreach (var ask in Questions.Values)
        {
            var error = await Assert.ThrowsAnyAsync<PermitApiException>(() => ask(permit, Stop));
            Assert.Equal(status, error.StatusCode);
        }
        Assert.Equal(Questions.Count, server.Requests.Count);
    }

    [Theory]
    [InlineData(201)]
    [InlineData(202)]
    [InlineData(203)]
    [InlineData(204)]
    [InlineData(206)]
    public async Task Another_success_status_throws_even_if_its_body_allows(int status)
    {
        foreach (var (route, ask) in Questions)
        {
            using var server = new RawServer(
                RawServer.Status(200, Replies[route]),
                RawServer.Status(status, Replies[route])
            );
            using var permit = Calls.ClientOf(server);
            await ask(permit, Stop);
            var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
                ask(permit, Stop)
            );
            Assert.Equal(status, error.StatusCode);
            Assert.EndsWith(
                "only status 200 answers a question to the PDP",
                error.Message,
                StringComparison.Ordinal
            );
            Assert.Equal(2, server.Requests.Count);
        }
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Each_question_has_its_route_and_its_name(string route)
    {
        using var server = new RawServer(RawServer.Status(401));
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<PermitUnauthorizedException>(() =>
            Questions[route](permit, Stop)
        );
        Assert.Equal(route.Split(' '), Assert.Single(server.Requests).Line.Split(' ', '?')[..2]);
        Assert.Contains(error.Operation, MethodListTests.MethodsOf(route));
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task A_cancelled_question_sends_nothing(string route)
    {
        using var server = new RawServer(RawServer.Status(401));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Questions[route](permit, new CancellationToken(true))
        );
        Assert.Equal(0, server.Connections);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task A_question_is_asked_again_after_a_failure_that_can_pass(string route)
    {
        using var server = new RawServer(RawServer.Status(503), RawServer.Status(401));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<PermitUnauthorizedException>(() => Questions[route](permit, Stop));
        Assert.Equal(2, server.Requests.Count);
        Assert.Equal(server.Requests[0].Body, server.Requests[1].Body);
    }

    [Fact]
    public async Task Each_of_many_checks_gets_its_own_answer()
    {
        using var server = new RawServer(
            (request, connection, stopped) =>
            {
                using var body = JsonDocument.Parse(request.Body);
                var user = body.RootElement.GetProperty("user").GetProperty("key").GetString()!;
                var allow = user.EndsWith('0') ? "true" : "false";
                var answer = RawServer.Status(200, $$"""{"allow":{{allow}}}""");
                return answer(request, connection, stopped);
            }
        );
        using var permit = Calls.ClientOf(server);
        var decisions = await Task.WhenAll(
            Enumerable
                .Range(0, 200)
                .Select(user =>
                    permit.CheckAsync(
                        FormattableString.Invariant($"{user}"),
                        "read",
                        "d",
                        null,
                        Stop
                    )
                )
        );
        Assert.Equal(Enumerable.Range(0, 200).Select(user => user % 10 == 0), decisions);
    }

    [Fact]
    public async Task A_test_double_needs_only_the_bulk_check_to_filter()
    {
        using Permit permit = new EvenOnly();
        Assert.Equal([0, 2], await FilterAsync(permit, 4));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            permit.CheckAsync("u", "read", "document", null, Stop)
        );
        Assert.StartsWith("CheckAsync has no result", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Filtering_keeps_the_objects_that_it_asked_for()
    {
        List<int> objects = [0, 1, 2, 3];
        using Permit permit = new EvenOnly { BeforeAnswer = objects.Clear };
        var kept = await permit.FilterObjectsAsync(
            "u",
            "read",
            objects,
            id => FormattableString.Invariant($"document:{id}"),
            null,
            Stop
        );
        Assert.Equal([0, 2], kept);
        Assert.Empty(objects);
    }

    [Fact]
    public async Task The_details_of_a_reply_show_no_attributes_in_a_log()
    {
        const string Body = $$"""
            {
              "document:report-7": {
                "tenant": {{Tenant}},
                "resource": {
                  "key": "report-7",
                  "type": "document",
                  "attributes": {"owner": "canary"}
                },
                "permissions": ["document:read"]
              }
            }
            """;
        using var server = new RawServer(RawServer.Status(200, Body));
        using var permit = Calls.ClientOf(server);
        var found = await permit.GetUserPermissionsAsync(new("u"), Stop);
        Assert.Equal(
            "ObjectPermissions { Tenant = TenantDetails { Key = acme, Attributes = [REDACTED] },"
                + " Resource = ResourceDetails { Type = document, Key = report-7,"
                + " Attributes = [REDACTED] }, Permissions = [document:read], Roles = [] }",
            found["document:report-7"].ToString()
        );
    }

    private static CheckRequest[] Checks(int count) =>
        [
            .. Enumerable
                .Range(0, count)
                .Select(id => new CheckRequest(
                    "u",
                    "read",
                    FormattableString.Invariant($"document:{id}")
                )),
        ];

    private static Task<IReadOnlyList<int>> FilterAsync(Permit permit, int count) =>
        permit.FilterObjectsAsync(
            "u",
            "read",
            [.. Enumerable.Range(0, count)],
            id => FormattableString.Invariant($"document:{id}"),
            null,
            Stop
        );

    private sealed class EvenOnly : Permit
    {
        public Action BeforeAnswer { get; init; } = () => { };

        public override Task<IReadOnlyList<bool>> BulkCheckAsync(
            IReadOnlyList<CheckRequest> checks,
            IReadOnlyDictionary<string, object?>? context = null,
            CancellationToken cancellationToken = default
        )
        {
            BeforeAnswer();
            return Task.FromResult<IReadOnlyList<bool>>([
                .. checks.Select(check => check.Resource.Key is "0" or "2"),
            ]);
        }
    }
}
