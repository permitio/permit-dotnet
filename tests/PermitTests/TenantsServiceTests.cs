using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class TenantsServiceTests
{
    private const string Tenants = "/v2/facts/p/e/tenants";
    private const string BulkTenants = "/v2/facts/p/e/bulk/tenants";

    private static readonly string Tenant = Calls.SampleOf("TenantRead");
    private static readonly string User = Calls.SampleOf("UserRead");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Tenant}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new TenantListOptions
        {
            Page = 2,
            PerPage = 5,
            Search = "a b",
            Attributes = new Dictionary<string, object?> { ["tier"] = "gold", ["level"] = 2 },
            IncludeTotalCount = true,
        };
        var page = await permit.Tenants.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        const string Query = "search=a%20b&attr_tier=gold&attr_level=2&include_total_count=true";
        Assert.Equal(
            $"GET {Tenants}?{Query}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Tenant},{Tenant}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new TenantListOptions
        {
            Page = 3,
            PerPage = 2,
            Search = "acme",
        };
        var tenants = await permit.Tenants.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, tenants.Count);
        Assert.Equal(
            [
                $"GET {Tenants}?search=acme&page=3&per_page=2 HTTP/1.1",
                $"GET {Tenants}?search=acme&page=4&per_page=2 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Reads_a_page_of_the_users_of_a_tenant()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{User}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new TenantUserListOptions
        {
            Page = 2,
            PerPage = 5,
            Search = "a b",
            Role = "admin",
            IncludeResourceInstanceRoles = true,
        };
        var page = await permit.Tenants.ListTenantUsersAsync("my co", options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        const string Query = "search=a%20b&role=admin&include_resource_instance_roles=true";
        Assert.Equal(
            $"GET {Tenants}/my%20co/users?{Query}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_users_of_a_tenant()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{User},{User}],\"total_count\":6}}"),
            RawServer.Status(200, "{\"data\":[],\"total_count\":6}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new TenantUserListOptions
        {
            Page = 3,
            PerPage = 2,
            Role = "admin",
        };
        var users = await permit
            .Tenants.ListAllTenantUsersAsync("my co", options, Stop)
            .ToListAsync(Stop);
        Assert.Equal(2, users.Count);
        Assert.Equal(
            [
                $"GET {Tenants}/my%20co/users?role=admin&page=3&per_page=2 HTTP/1.1",
                $"GET {Tenants}/my%20co/users?role=admin&page=4&per_page=2 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Lists_the_users_of_a_tenant_without_a_role()
    {
        using var server = new RawServer(RawServer.Status(200, "{\"data\":[],\"total_count\":0}"));
        using var permit = Calls.ClientOf(server);
        var options = new TenantUserListOptions { Role = "" };
        await permit.Tenants.ListTenantUsersAsync("acme", options, Stop);
        Assert.Equal(
            $"GET {Tenants}/acme/users?role=&page=1 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Refuses_a_blank_filter()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        TenantListOptions[] blankForTenants =
        [
            new() { Search = " " },
            new() { Attributes = new Dictionary<string, object?>() },
        ];
        foreach (var options in blankForTenants)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.Tenants.ListAsync(options, Stop)
            );
        }
        TenantUserListOptions[] blankForUsers = [new() { Search = "" }, new() { Role = " " }];
        foreach (var options in blankForUsers)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.Tenants.ListTenantUsersAsync("acme", options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    /// <summary>The text to search for can be the name or the email of a person.</summary>
    [Fact]
    public void The_options_for_users_print_without_the_text_to_search_for()
    {
        var options = new TenantUserListOptions
        {
            PerPage = 5,
            Search = "ann@example.com",
            Role = "admin",
        };
        Assert.Equal(
            "TenantUserListOptions { Page = 1, PerPage = 5, Search = [REDACTED], Role = admin,"
                + " IncludeResourceInstanceRoles = False }",
            options.ToString()
        );
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Tenant));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("tenant", () =>
            permit.Tenants.CreateAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("update", () =>
            permit.Tenants.UpdateAsync("acme", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("user", () =>
            permit.Tenants.AddUserAsync("acme", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("tenants", () =>
            permit.Tenants.BulkCreateAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("tenants", () =>
            permit.Tenants.BulkDeleteAsync(null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Refuses_a_bulk_call_without_tenants()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentException>("tenants", () =>
            permit.Tenants.BulkCreateAsync([], Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>("tenants", () =>
            permit.Tenants.BulkDeleteAsync([], Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Creates_a_tenant()
    {
        using var server = new RawServer(RawServer.Status(200, Tenant));
        using var permit = Calls.ClientOf(server);
        var tenant = await permit.Tenants.CreateAsync(
            new TenantCreate
            {
                Key = "acme",
                Name = "Acme",
                Attributes = new Dictionary<string, object?> { ["tier"] = "gold" },
            },
            Stop
        );
        Assert.Equal("text", tenant.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Tenants} HTTP/1.1", request.Line);
        Assert.Equal("""{"attributes":{"tier":"gold"},"key":"acme","name":"Acme"}""", request.Body);
    }

    [Fact]
    public async Task Waits_until_the_pdp_has_the_tenant()
    {
        using var server = new RawServer(RawServer.Status(200, Tenant));
        using var permit = Calls.ClientOf(server, factsViaPdp: true);
        var tenants = permit.Tenants.WithWaitForSync(TimeSpan.FromSeconds(3), SyncPolicy.Fail);
        await tenants.CreateAsync(new TenantCreate { Key = "acme", Name = "Acme" }, Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST /facts/tenants HTTP/1.1", request.Line);
        Assert.Equal("3", request.Header("X-Wait-Timeout"));
        Assert.Equal("fail", request.Header("X-Timeout-Policy"));
    }

    [Fact]
    public async Task Reads_a_tenant()
    {
        using var server = new RawServer(RawServer.Status(200, Tenant));
        using var permit = Calls.ClientOf(server);
        var tenant = await permit.Tenants.GetAsync("my co", Stop);
        Assert.Equal("text", tenant.Key);
        Assert.Equal($"GET {Tenants}/my%20co HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_a_tenant()
    {
        using var server = new RawServer(RawServer.Status(200, Tenant));
        using var permit = Calls.ClientOf(server);
        var update = new TenantUpdate { Name = "Acme", ClearDescription = true };
        var tenant = await permit.Tenants.UpdateAsync("my co", update, Stop);
        Assert.Equal("text", tenant.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Tenants}/my%20co HTTP/1.1", request.Line);
        Assert.Equal("""{"description":null,"name":"Acme"}""", request.Body);
    }

    [Fact]
    public async Task Deletes_a_tenant()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.Tenants.DeleteAsync("my co", Stop);
        Assert.Equal($"DELETE {Tenants}/my%20co HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Creates_a_user_in_a_tenant()
    {
        using var server = new RawServer(RawServer.Status(200, User));
        using var permit = Calls.ClientOf(server);
        var user = await permit.Tenants.AddUserAsync(
            "my co",
            new UserCreate { Key = "ann", FirstName = "Ann" },
            Stop
        );
        Assert.Equal("text", user.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Tenants}/my%20co/users HTTP/1.1", request.Line);
        Assert.Equal("""{"first_name":"Ann","key":"ann"}""", request.Body);
    }

    [Fact]
    public async Task Removes_a_user_from_a_tenant()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.Tenants.RemoveUserAsync("my co", "a b", Stop);
        Assert.Equal(
            $"DELETE {Tenants}/my%20co/users/a%20b HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Creates_several_tenants()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        await permit.Tenants.BulkCreateAsync(
            [
                new TenantCreate { Key = "acme", Name = "Acme" },
                new TenantCreate { Key = "umbrella", Name = "Umbrella" },
            ],
            Stop
        );
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {BulkTenants} HTTP/1.1", request.Line);
        Assert.Equal(
            """{"operations":[{"key":"acme","name":"Acme"},"""
                + """{"key":"umbrella","name":"Umbrella"}]}""",
            request.Body
        );
    }

    [Fact]
    public async Task Deletes_several_tenants()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        await permit.Tenants.BulkDeleteAsync(["acme", "my co"], Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"DELETE {BulkTenants} HTTP/1.1", request.Line);
        Assert.Equal("""{"idents":["acme","my co"]}""", request.Body);
    }
}
