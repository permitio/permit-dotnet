using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using PermitSDK.Models;
using PermitSDK.OpenAPI;
using PermitSDK.OpenAPI.Models;
using Xunit;
using PdpError = PermitSDK.PDP.OpenAPI.PermitApiException;

namespace PermitSDK.Tests;

public class PermitClientTests : IAsyncLifetime
{
    private readonly WebApplication server;
    private string url;
    private int status = StatusCodes.Status200OK;
    private string response = "{}";
    private string path;
    private string method;
    private string authorization;
    private string body;

    public PermitClientTests()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        server = builder.Build();
        server.Urls.Add("http://127.0.0.1:0");
        server.Run(async context =>
        {
            path = context.Request.Path;
            method = context.Request.Method;
            authorization = context.Request.Headers.Authorization;
            using var reader = new StreamReader(context.Request.Body);
            body = await reader.ReadToEndAsync(context.RequestAborted);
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
