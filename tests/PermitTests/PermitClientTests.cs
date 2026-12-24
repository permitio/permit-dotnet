using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using PermitSDK.Models;
using PermitSDK.OpenAPI;
using PermitSDK.OpenAPI.Models;
using Xunit;
using PdpClient = PermitSDK.PDP.OpenAPI.PermitClient;
using PdpError = PermitSDK.PDP.OpenAPI.PermitApiException;

namespace PermitSDK.Tests;

public class PermitClientTests : IAsyncLifetime
{
    private readonly WebApplication server;
    private string url;
    private int status = StatusCodes.Status200OK;
    private string response = "{}";
    private readonly Queue<string> pages = new();
    private string path;
    private IQueryCollection query;
    private string method;
    private string authorization;
    private string body;

    public PermitClientTests()
    {
        // The other builders watch settings files, which can block each test for seconds on macOS.
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseKestrelCore();
        server = builder.Build();
        server.Urls.Add("http://127.0.0.1:0");
        server.Run(async context =>
        {
            path = context.Request.Path;
            query = context.Request.Query;
            method = context.Request.Method;
            authorization = context.Request.Headers.Authorization;
            using var reader = new StreamReader(context.Request.Body);
            body = await reader.ReadToEndAsync(context.RequestAborted);
            if (pages.TryDequeue(out var page))
            {
                response = page;
            }
            context.Response.StatusCode = status;
            if (status != StatusCodes.Status204NoContent)
            {
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(response, context.RequestAborted);
            }
        });
    }

    public async ValueTask InitializeAsync()
    {
        await server.StartAsync(TestContext.Current.CancellationToken);
        url = server.Urls.Single() + "/gateway";
    }

    public ValueTask DisposeAsync() => server.DisposeAsync();

    [Fact]
    public void DefaultConfigurationRequiresNoNetwork()
    {
        var permit = new Permit("test-only");
        Assert.Equal("test-only", permit.Config.Token);
        Assert.Equal(Permit.DEFAULT_PDP_URL, permit.Config.Pdp);
        Assert.Equal(Permit.DEFAULT_API_URL, permit.Config.ApiUrl);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("/", false)]
    [InlineData("///", true)]
    public async Task CheckPreservesPathPrefixAndSendsOneSlash(string suffix, bool allow)
    {
        response = JsonSerializer.Serialize(new { allow });
        var permit = new Permit("test-only", pdp: url + suffix, raiseErrors: true);

        Assert.Equal(allow, await permit.Check("alice", "read", "folder:notes"));
        Assert.Equal("/gateway/allowed", path);
        Assert.Equal("POST", method);
        Assert.Equal("Bearer test-only", authorization);
        using var request = JsonDocument.Parse(body);
        var resource = request.RootElement.GetProperty("resource");
        Assert.Equal("folder", resource.GetProperty("type").GetString());
        Assert.Equal("notes", resource.GetProperty("key").GetString());
        Assert.Equal("default", resource.GetProperty("tenant").GetString());
    }

    [Fact]
    public async Task BulkCheckReturnsOrderedDecisions()
    {
        response = """{"allow":[{"allow":false},{"allow":true}]}""";
        var permit = new Permit("test-only", pdp: url + "/", raiseErrors: true);
        var results = await permit.BulkCheck(new List<CheckQuery>
        {
            new("alice", "write", "record:1", null),
            new("alice", "read", "record:1", null)
        });

        Assert.Equal([false, true], results);
        Assert.Equal("/gateway/allowed/bulk", path);
    }

    [Fact]
    public async Task PermissionLookupUsesTheConfiguredPdp()
    {
        var permit = new Permit("test-only", pdp: url + "/", raiseErrors: true);
        Assert.Empty(await permit.Enforcer.GetUserPermissions("alice"));
        Assert.Equal("/gateway/user-permissions", path);
        Assert.Equal("Bearer test-only", authorization);
    }

    [Fact]
    public async Task CheckDeniesByDefaultAndReportsStatusWhenRequested()
    {
        status = StatusCodes.Status503ServiceUnavailable;
        var denied = new Enforcer(new Config("test-only"), url);
        Assert.False(await denied.Check("alice", "read", "folder"));

        var permit = new Permit("test-only", pdp: url, raiseErrors: true);
        var error = await Assert.ThrowsAsync<PdpError>(
            () => permit.Check("alice", "read", "folder")
        );
        Assert.Equal(status, error.StatusCode);
        Assert.Contains("PDP", error.Message);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("invalid")]
    public async Task MalformedCheckDeniesUnlessErrorsAreRequested(string invalid)
    {
        response = invalid;
        var denied = new Enforcer(new Config("test-only"), url);
        Assert.False(await denied.Check("alice", "read", "folder"));

        var permit = new Permit("test-only", pdp: url, raiseErrors: true);
        await Assert.ThrowsAsync<JsonException>(() => permit.Check("alice", "read", "folder"));
    }

    [Fact]
    public async Task ExplicitTenantAndAttributesArePreserved()
    {
        response = """{"allow":true}""";
        var permit = new Permit("test-only", pdp: url, debugMode: true);
        var resource = new ResourceInput(
            "folder", "notes", "office", new Dictionary<string, dynamic> { ["partition"] = 11 }
        );
        Assert.True(await permit.Check(new UserKey("alice"), "read", resource));

        using var request = JsonDocument.Parse(body);
        var sent = request.RootElement.GetProperty("resource");
        Assert.Equal("office", sent.GetProperty("tenant").GetString());
        Assert.Equal(11, sent.GetProperty("attributes").GetProperty("partition").GetInt32());
        Assert.Null(resource.context);
    }

    [Fact]
    public async Task InvalidResourceFailsBeforeMakingARequest()
    {
        var permit = new Permit("test-only", pdp: url);
        await Assert.ThrowsAsync<CreateResourceException>(
            () => permit.Check("alice", "read", "folder:notes:extra")
        );
        Assert.Null(path);
    }

    [Fact]
    public async Task FailedPdpQueriesReturnNoPermissionsByDefault()
    {
        status = StatusCodes.Status503ServiceUnavailable;
        var permit = new Permit("test-only", pdp: url);
        var queries = new List<CheckQuery> { new("alice", "read", "folder", null) };

        Assert.Empty(await permit.BulkCheck(queries));
        Assert.Empty(await permit.Enforcer.GetUserPermissions("alice"));

        var strict = new Permit("test-only", pdp: url, raiseErrors: true);
        await Assert.ThrowsAsync<PdpError>(() => strict.BulkCheck(queries));
        await Assert.ThrowsAsync<PdpError>(() => strict.Enforcer.GetUserPermissions("alice"));
    }

    [Fact]
    public async Task ElementsLoginUsesConfiguredApi()
    {
        response = """
            {"error":null,"error_code":0,"token":"test-only","extra":null,
             "redirect_url":"https://example.org/redirect"}
            """;
        var permit = new Permit("test-only", apiUrl: url + "/");
        var login = await permit.Elements.LoginAs("alice", "default");
        Assert.Equal("/gateway/v2/auth/elements_login_as", path);
        Assert.Equal("Bearer test-only", authorization);
        Assert.Equal("https://example.org/redirect", login.RedirectUrl);
        Assert.Equal(login.RedirectUrl, login.Content["url"]);
    }

    [Fact]
    public async Task ConnectionFailureIsActionableWithoutCredentials()
    {
        await server.StopAsync(TestContext.Current.CancellationToken);
        var permit = new Permit("test-only", pdp: url, raiseErrors: true);
        var error = await Assert.ThrowsAsync<HttpRequestException>(
            () => permit.Check("alice", "read", "folder")
        );
        Assert.Contains("PDP", error.Message);
        Assert.DoesNotContain("test-only", error.Message);
        Assert.IsType<HttpRequestException>(error.InnerException);
    }

    [Fact]
    public async Task DirectGroupsSupportFilteringAndSingleGroupLookup()
    {
        using var http = new HttpClient();
        var client = new PermitClient(url, http);
        var cancel = TestContext.Current.CancellationToken;
        const string group = """
            {"group_instance_key":"team:docs","group_tenant":"office",
             "group_resource_type_key":null}
            """;
        response = $$"""{"data":[{{group}}],"total_count":3,"page_count":3}""";

        var page = await client.List_direct_groupAsync(
            "project", "env", tenant: "office", resource: "team", search: "R&D",
            page: 2, per_page: 1, cancellationToken: cancel
        );

        Assert.Equal("GET", method);
        Assert.Equal("/gateway/v2/schema/project/env/groups/direct", path);
        Assert.Equal("office", query["tenant"].ToString());
        Assert.Equal("team", query["resource"].ToString());
        Assert.Equal("R&D", query["search"].ToString());
        Assert.Equal("2", query["page"].ToString());
        Assert.Equal("1", query["per_page"].ToString());
        Assert.Equal(3, page.Total_count);
        Assert.Equal("team:docs", Assert.Single(page.Data).Group_instance_key);

        response = group;
        var direct = await client.Get_direct_groupAsync("project", "env", "team:docs", cancel);
        Assert.Equal("/gateway/v2/schema/project/env/groups/direct/team:docs", path);
        Assert.Equal("office", direct.Group_tenant);
        Assert.Equal("group", direct.Group_resource_type_key);
    }

    [Fact]
    public async Task GroupHierarchyReturnsParentsAndChildren()
    {
        using var http = new HttpClient();
        var client = new PermitClient(url, http);
        var cancel = TestContext.Current.CancellationToken;
        response = """{"data":[{"group_instance_key":"team:docs"}],"total_count":1}""";

        var parents = await client.List_group_parentsAsync(
            "project", "env", "team:reports", cancellationToken: cancel
        );
        Assert.Equal("/gateway/v2/schema/project/env/groups/team:reports/parents", path);
        Assert.Equal("team:docs", Assert.Single(parents.Data).Group_instance_key);

        response = """{"data":[],"total_count":0}""";
        var children = await client.List_group_childrenAsync(
            "project", "env", "team:reports", cancellationToken: cancel
        );
        Assert.Equal("/gateway/v2/schema/project/env/groups/team:reports/children", path);
        Assert.Empty(children.Data);
    }

    [Fact]
    public async Task GroupRolesAndUsersUseSeparateResultTypes()
    {
        using var http = new HttpClient();
        var client = new PermitClient(url, http);
        var cancel = TestContext.Current.CancellationToken;
        response = """
            {"data":[{"key":"editor","resource":{"key":"document"},
            "resource_instance":{"key":"notes"}}],"total_count":1}
            """;
        var roles = await client.List_group_rolesAsync(
            "project", "env", "team:docs", cancellationToken: cancel
        );
        Assert.Equal("GET", method);
        Assert.Equal("/gateway/v2/schema/project/env/groups/team:docs/roles", path);
        var role = Assert.Single(roles.Data);
        Assert.Equal("editor", role.Key);
        Assert.Equal("document", role.Resource.Key);
        Assert.Equal("notes", role.Resource_instance.Key);

        response = """{"data":[{"key":"alice"}],"total_count":1}""";
        var users = await client.List_group_usersAsync(
            "project", "env", "team:docs", cancellationToken: cancel
        );
        Assert.Equal("/gateway/v2/schema/project/env/groups/team:docs/users", path);
        Assert.Equal("alice", Assert.Single(users.Data).Key);
    }

    [Fact]
    public async Task ElementsInvitesFilterByStatusAndHandleMissingResourceInstances()
    {
        using var http = new HttpClient();
        var client = new PermitClient(url, http);
        const string id = "01234567-89ab-4def-8123-456789abcdef";
        response = $$"""
            {"data":[{"resource_instance_id":"{{id}}"},{"resource_instance_id":null},{}],
             "total_count":3}
            """;
        var invites = await client.List_elements_user_invitesAsync(
            "config", "project", "env", status: UserInviteStatus.Pending, resource_instance_id: id,
            cancellationToken: TestContext.Current.CancellationToken
        );

        Assert.Equal("GET", method);
        Assert.Equal("/gateway/v2/elements/project/env/config/config/data/user-invites", path);
        Assert.Equal("pending", query["status"].ToString());
        Assert.Equal(id, query["resource_instance_id"].ToString());
        Assert.Collection(
            invites.Data,
            item => Assert.Equal(Guid.Parse(id), item.Resource_instance_id),
            item => Assert.Null(item.Resource_instance_id),
            item => Assert.Null(item.Resource_instance_id)
        );
    }

    [Fact]
    public void OptionalFieldsPreserveExistingSerializedRequests()
    {
        static string Serialize(object value) => Newtonsoft.Json.JsonConvert.SerializeObject(value);

        var create = new ElementsUserInviteCreate();
        var update = new ElementsUserInviteUpdate();
        var config = new PdpValues();
        Assert.DoesNotContain("resource_instance_id", Serialize(create));
        Assert.DoesNotContain("resource_instance_id", Serialize(update));
        Assert.DoesNotContain("OPA_DECISION_LOG_ENABLED", Serialize(config));

        var id = Guid.NewGuid();
        create.Resource_instance_id = id;
        update.Resource_instance_id = id;
        config.OPA_DECISION_LOG_ENABLED = false;
        Assert.Contains(id.ToString(), Serialize(create));
        Assert.Contains(id.ToString(), Serialize(update));
        Assert.Contains("\"OPA_DECISION_LOG_ENABLED\":false", Serialize(config));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(204)]
    public async Task LocalPdpRoleRemovalSendsTheAssignmentAndAcceptsEmptySuccess(int code)
    {
        status = code;
        response = "";
        using var http = new HttpClient();
        var client = new PdpClient(url, http);
        var assignment = new RoleAssignmentRemove
        {
            User = "alice",
            Role = "editor",
            Tenant = "office",
            Resource_instance = "document:notes"
        };
        await client.Delete_role_assignment_facts_role_assignments_deleteAsync(
            "Bearer test-only", assignment, TestContext.Current.CancellationToken
        );

        Assert.Equal("DELETE", method);
        Assert.Equal("/gateway/facts/role_assignments", path);
        Assert.Equal("Bearer test-only", authorization);
        using var sent = JsonDocument.Parse(body);
        var payload = sent.RootElement;
        Assert.Equal("alice", payload.GetProperty("user").GetString());
        Assert.Equal("editor", payload.GetProperty("role").GetString());
        Assert.Equal("office", payload.GetProperty("tenant").GetString());
        Assert.Equal("document:notes", payload.GetProperty("resource_instance").GetString());
    }

    [Fact]
    public async Task LocalPdpUserRoleRemovalUsesThePathForTheUser()
    {
        status = StatusCodes.Status204NoContent;
        using var http = new HttpClient();
        var client = new PdpClient(url, http);
        var assignment = new UserRoleRemove { Role = "editor", Tenant = "office" };
        await client.Unassign_user_role_facts_users__user_id__roles_deleteAsync(
            "alice", "Bearer test-only", assignment, TestContext.Current.CancellationToken
        );

        Assert.Equal("DELETE", method);
        Assert.Equal("/gateway/facts/users/alice/roles", path);
        Assert.Equal("Bearer test-only", authorization);
        using var sent = JsonDocument.Parse(body);
        Assert.Equal("editor", sent.RootElement.GetProperty("role").GetString());
        Assert.Equal("office", sent.RootElement.GetProperty("tenant").GetString());
        Assert.False(sent.RootElement.TryGetProperty("user", out _));
        Assert.False(sent.RootElement.TryGetProperty("resource_instance", out _));
    }

    [Fact]
    public async Task LocalPdpRoleRemovalsRejectMissingBodiesBeforeSending()
    {
        using var http = new HttpClient();
        var client = new PdpClient(url, http);
        var cancel = TestContext.Current.CancellationToken;
        await Assert.ThrowsAsync<ArgumentNullException>("body", () =>
            client.Delete_role_assignment_facts_role_assignments_deleteAsync(
                "Bearer test-only", null!, cancel
            ));
        await Assert.ThrowsAsync<ArgumentNullException>("body", () =>
            client.Unassign_user_role_facts_users__user_id__roles_deleteAsync(
                "alice", "Bearer test-only", null!, cancel
            ));
        Assert.Null(path);
    }

    [Theory]
    [InlineData("role", "editor")]
    [InlineData("tenant", "office")]
    [InlineData("resource", "document")]
    [InlineData("resource_instance", "document:notes")]
    public async Task RoleAssignmentListsSendEachFilter(string filter, string value)
    {
        response = """{"data":[],"total_count":0}""";
        var permit = new Permit("test-only", apiUrl: url, projectId: "project", envId: "env");
        string ValueOf(string name) => name == filter ? value : null;
        void AssertOnlyThisFilterWasSent()
        {
            Assert.Equal("/gateway/v2/facts/project/env/role_assignments", path);
            Assert.Equal("alice", query["user"].ToString());
            foreach (var name in new[] { "role", "tenant", "resource", "resource_instance" })
            {
                Assert.Equal(ValueOf(name) ?? "", query[name].ToString());
            }
        }

        await permit.Api.ListAssignedRoles(
            "alice", ValueOf("role"), ValueOf("tenant"), ValueOf("resource"),
            ValueOf("resource_instance")
        );
        AssertOnlyThisFilterWasSent();

        query = null;
        await permit.Api.GetAssignedRoles(
            "alice", ValueOf("tenant"), ValueOf("role"), ValueOf("resource"),
            ValueOf("resource_instance")
        );
        AssertOnlyThisFilterWasSent();
    }

    [Fact]
    public async Task ListAssignedRolesReturnsEveryPage()
    {
        pages.Enqueue("""{"data":[{"role":"viewer"}],"total_count":2,"page_count":2}""");
        pages.Enqueue("""{"data":[{"role":"editor"}],"total_count":2,"page_count":2}""");
        var permit = new Permit("test-only", apiUrl: url, projectId: "project", envId: "env");

        var assignments = await permit.Api.ListAssignedRoles("alice", tenantId: "office");

        Assert.Equal(["viewer", "editor"], assignments.Data.Select(item => item.Role));
        Assert.Equal(2, assignments.Total_count);
        Assert.Equal(1, assignments.Page_count);
        Assert.Equal("2", query["page"].ToString());
        Assert.Equal("office", query["tenant"].ToString());
    }

    [Fact]
    public async Task ListAssignedRolesEndsWhenAssignmentsDisappearMeanwhile()
    {
        pages.Enqueue("""{"data":[{"role":"viewer"}],"total_count":2,"page_count":2}""");
        pages.Enqueue("""{"data":[],"total_count":1,"page_count":1}""");
        var permit = new Permit("test-only", apiUrl: url, projectId: "project", envId: "env");

        var assignments = await permit.Api.ListAssignedRoles("alice");

        Assert.Equal("viewer", Assert.Single(assignments.Data).Role);
        Assert.Equal("2", query["page"].ToString());
    }

    [Fact]
    public async Task GetAssignedRolesReturnsTheRequestedPageOnly()
    {
        response = """{"data":[{"role":"editor"}],"total_count":5,"page_count":5}""";
        var permit = new Permit("test-only", apiUrl: url, projectId: "project", envId: "env");

        var assignments = await permit.Api.GetAssignedRoles("alice", page: 3, perPage: 1);

        Assert.Single(assignments.Data);
        Assert.Equal(5, assignments.Page_count);
        Assert.Equal("3", query["page"].ToString());
        Assert.Equal("1", query["per_page"].ToString());
    }

    [Fact]
    public async Task RelationshipTuplesCanLackTheIdOfTheirObject()
    {
        const string tuple = """
            {"subject":"team:docs","relation":"owner","object":"document:notes","object_id":null}
            """;
        var permit = new Permit("test-only", apiUrl: url, projectId: "project", envId: "env");

        response = tuple;
        var created = await permit.Api.CreateRelationshipTuple(new RelationshipTupleCreate
        {
            Subject = "team:docs",
            Relation = "owner",
            Object = "document:notes"
        });
        Assert.Equal("document:notes", created.Object);
        Assert.Equal(Guid.Empty, created.Object_id);

        response = $$"""{"data":[{{tuple}}],"total_count":1}""";
        var listed = await permit.Api.ListRelationshipTuples();
        Assert.Equal("document:notes", Assert.Single(listed.Data).Object);
    }

    [Fact]
    public async Task RemovingRoleWithoutResponseBodySucceeds()
    {
        status = StatusCodes.Status204NoContent;
        var permit = new Permit(
            "test-only", apiUrl: url + "//", projectId: "project", envId: "env"
        );
        await permit.Api.UnassignRole("alice", "editor", "default");
        Assert.Equal("DELETE", method);
        Assert.Equal("/gateway/v2/facts/project/env/role_assignments", path);
        Assert.Equal("Bearer test-only", authorization);
    }

    [Fact]
    public async Task RemovingRoleThroughUserEndpointAllowsNoContent()
    {
        status = StatusCodes.Status204NoContent;
        using var http = new HttpClient();
        var client = new PermitClient(url, http);

        var result = await client.Unassign_role_from_userAsync(
            "alice", "project", "env", new UserRoleRemove(),
            cancellationToken: TestContext.Current.CancellationToken
        );
        Assert.Null(result);
        Assert.Equal("/gateway/v2/facts/project/env/users/alice/roles", path);
    }

    [Fact]
    public async Task RemovingRoleCanReturnTheDeletedAssignment()
    {
        response = """{"role":"editor","user":"alice","tenant":"default"}""";
        using var http = new HttpClient();
        var client = new PermitClient(url, http);
        var result = await client.Unassign_roleAsync(
            "project", "env", new RoleAssignmentRemove(), return_deleted: true,
            cancellationToken: TestContext.Current.CancellationToken
        );
        Assert.Equal("editor", result.Role);
    }

    [Theory]
    [InlineData(200, "null")]
    [InlineData(404, "{}")]
    public async Task RemovingRoleRejectsMissingBodyOrUnknownRole(int code, string content)
    {
        status = code;
        response = content;
        using var http = new HttpClient();
        var client = new PermitClient(url, http);

        var error = await Assert.ThrowsAsync<PermitApiException>(
            () => client.Unassign_roleAsync(
                "project", "env", new RoleAssignmentRemove(),
                cancellationToken: TestContext.Current.CancellationToken
            )
        );
        Assert.Equal(code, error.StatusCode);
    }
}
