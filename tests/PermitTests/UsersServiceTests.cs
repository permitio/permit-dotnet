using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class UsersServiceTests
{
    private const string Users = "/v2/facts/p/e/users";

    private const string Bulk = "/v2/facts/p/e/bulk/users";
    private const string Assignments = "/v2/facts/p/e/role_assignments";
    private const string AdminInTenant = """{"role":"admin","tenant":"t"}""";

    private static readonly string User = Calls.SampleOf("UserRead");
    private static readonly string Assignment = Calls.SampleOf("RoleAssignmentRead");

    private static readonly UserCreate WithRole = new()
    {
        Key = "a b",
        RoleAssignments = [new UserRoleCreate { Role = "admin", Tenant = "t" }],
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{User}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new UserListOptions
        {
            Page = 2,
            PerPage = 5,
            Search = "a b",
            SearchOperator = SearchOperator.Startswith,
            Role = "admin",
            IncludeResourceInstanceRoles = true,
        };
        var page = await permit.Users.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        const string Query =
            "search=a%20b&search_operator=startswith&role=admin"
            + "&include_resource_instance_roles=true";
        Assert.Equal(
            $"GET {Users}?{Query}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Lists_users_without_a_role()
    {
        using var server = new RawServer(RawServer.Status(200, "{\"data\":[],\"total_count\":0}"));
        using var permit = Calls.ClientOf(server);
        await permit.Users.ListAsync(new UserListOptions { Role = "" }, Stop);
        Assert.Equal($"GET {Users}?role=&page=1 HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{User},{User}],\"total_count\":2}}"),
            RawServer.Status(200, "{\"data\":[],\"total_count\":2}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new UserListOptions { Role = "admin" };
        var users = await permit.Users.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, users.Count);
        Assert.Equal(
            [
                $"GET {Users}?role=admin&page=1&per_page=100 HTTP/1.1",
                $"GET {Users}?role=admin&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refuses_a_blank_filter()
    {
        using var server = new RawServer(RawServer.Status(200, "{\"data\":[]}"));
        using var permit = Calls.ClientOf(server);
        UserListOptions[] blank =
        [
            new() { Search = "" },
            new() { SearchOperator = default(SearchOperator) },
            new() { Role = " " },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.Users.ListAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    /// <summary>The text to search for can be the name or the email of a person.</summary>
    [Fact]
    public void The_options_print_without_the_text_to_search_for()
    {
        var options = new UserListOptions
        {
            Search = "ann@example.com",
            SearchOperator = SearchOperator.Contains,
            Role = "admin",
        };
        Assert.Equal(
            "UserListOptions { Page = 1, Search = [REDACTED], SearchOperator = contains,"
                + " Role = admin, IncludeResourceInstanceRoles = False }",
            options.ToString()
        );
    }

    [Fact]
    public async Task Reads_a_user()
    {
        using var server = new RawServer(RawServer.Status(200, User));
        using var permit = Calls.ClientOf(server);
        var user = await permit.Users.GetAsync("a b", Stop);
        Assert.Equal("text", user.Key);
        Assert.Equal($"GET {Users}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Creates_a_user()
    {
        using var server = new RawServer(RawServer.Status(201, User));
        using var permit = Calls.ClientOf(server);
        var user = await permit.Users.CreateAsync(WithRole, Stop);
        Assert.Equal("text", user.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Users} HTTP/1.1", request.Line);
        Assert.Equal($$"""{"key":"a b","role_assignments":[{{AdminInTenant}}]}""", request.Body);
    }

    [Fact]
    public async Task Updates_a_user()
    {
        using var server = new RawServer(RawServer.Status(200, User));
        using var permit = Calls.ClientOf(server);
        var update = new UserUpdate { FirstName = "Ann", ClearEmail = true };
        var user = await permit.Users.UpdateAsync("a b", update, Stop);
        Assert.Equal("text", user.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Users}/a%20b HTTP/1.1", request.Line);
        Assert.Equal("""{"email":null,"first_name":"Ann"}""", request.Body);
    }

    [Theory]
    [InlineData(false, 201, true)]
    [InlineData(false, 200, false)]
    [InlineData(true, 201, true)]
    [InlineData(true, 200, false)]
    public async Task Syncs_a_user_and_tells_whether_it_is_new(
        bool viaPdp,
        int status,
        bool created
    )
    {
        using var server = new RawServer(RawServer.Status(status, User));
        using var permit = Calls.ClientOf(server, viaPdp);
        var result = await permit.Users.SyncAsync(WithRole, Stop);
        Assert.Equal(("text", created), (result.User.Key, result.Created));
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PUT {(viaPdp ? "/facts/users" : Users)}/a%20b HTTP/1.1", request.Line);
        Assert.Equal($$"""{"key":"a b","role_assignments":[{{AdminInTenant}}]}""", request.Body);
    }

    [Fact]
    public async Task Deletes_a_user()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.Users.DeleteAsync("a b", Stop);
        Assert.Equal($"DELETE {Users}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Assigns_a_role()
    {
        using var server = new RawServer(RawServer.Status(201, Assignment));
        using var permit = Calls.ClientOf(server);
        var role = new UserRoleCreate { Role = "admin", Tenant = "t" };
        var assignment = await permit.Users.AssignRoleAsync("a b", role, Stop);
        Assert.Equal("text", assignment.Role);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Users}/a%20b/roles HTTP/1.1", request.Line);
        Assert.Equal(AdminInTenant, request.Body);
    }

    /// <summary>
    /// The API refuses to add a user to a tenant twice, so that the caller would see a conflict of
    /// the call with itself.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Assigns_a_role_again_after_a_failure_but_adds_to_a_tenant_once(bool viaPdp)
    {
        using var server = new RawServer(
            RawServer.Status(500),
            RawServer.Status(201, Assignment),
            RawServer.Status(500)
        );
        using var permit = Calls.ClientOf(server, viaPdp);
        var role = new UserRoleCreate { Role = "admin", Tenant = "t" };
        await permit.Users.AssignRoleAsync("u", role, Stop);
        Assert.Equal(2, server.Requests.Count);
        var member = role with { Role = "__role_tenant_association" };
        await Assert.ThrowsAsync<PermitServerException>(() =>
            permit.Users.AssignRoleAsync("u", member, Stop)
        );
        Assert.Equal(3, server.Requests.Count);
    }

    [Fact]
    public async Task Removes_a_role()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        var role = new UserRoleRemove { Role = "admin", Tenant = "t" };
        await permit.Users.UnassignRoleAsync("a b", role, Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"DELETE {Users}/a%20b/roles HTTP/1.1", request.Line);
        Assert.Equal(AdminInTenant, request.Body);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("t", "&tenant=t")]
    public async Task Reads_all_roles_of_a_user(string? tenant, string filter)
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Assignment}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var roles = await permit
            .Users.ListAllAssignedRolesAsync("a b", tenant, Stop)
            .ToListAsync(Stop);
        Assert.Equal("text", Assert.Single(roles).Role);
        Assert.Equal(
            [
                $"GET {Assignments}?user=a%20b{filter}&page=1&per_page=1000 HTTP/1.1",
                $"GET {Assignments}?user=a%20b{filter}&page=2&per_page=1000 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    /// <summary>Without its filter, the list would have the roles of every user.</summary>
    [Fact]
    public void Never_reads_the_roles_of_all_users()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        Assert.Throws<ArgumentNullException>("user", () =>
            permit.Users.ListAllAssignedRolesAsync(null!, cancellationToken: Stop)
        );
        Assert.Throws<ArgumentException>("user", () =>
            permit.Users.ListAllAssignedRolesAsync(" ", "t", Stop)
        );
        Assert.Throws<ArgumentException>(() =>
            permit.Users.ListAllAssignedRolesAsync("u", "", Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Creates_replaces_and_deletes_users_in_bulk()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        UserCreate[] users = [WithRole, new() { Key = "c" }];
        await permit.Users.BulkCreateAsync(users, Stop);
        await permit.Users.BulkReplaceAsync(users, Stop);
        await permit.Users.BulkDeleteAsync(["a b", "c"], Stop);
        var body =
            $$"""{"operations":[{"key":"a b","role_assignments":[{{AdminInTenant}}]},"""
            + """{"key":"c"}]}""";
        Assert.Equal(
            [
                ($"POST {Bulk} HTTP/1.1", body),
                ($"PUT {Bulk} HTTP/1.1", body),
                ($"DELETE {Bulk} HTTP/1.1", """{"idents":["a b","c"]}"""),
            ],
            server.Requests.Select(request => (request.Line, request.Body))
        );
    }

    [Fact]
    public async Task Refuses_a_missing_body_and_an_empty_bulk_call()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("user", () =>
            permit.Users.SyncAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("role", () =>
            permit.Users.AssignRoleAsync("u", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>("users", () =>
            permit.Users.BulkCreateAsync([], Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>("users", () =>
            permit.Users.BulkReplaceAsync([], Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>("users", () =>
            permit.Users.BulkDeleteAsync([], Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Waits_until_the_pdp_has_the_change()
    {
        using var server = new RawServer(RawServer.Status(200, User));
        using var permit = Calls.ClientOf(server, factsViaPdp: true);
        var users = permit.Users.WithWaitForSync(TimeSpan.FromSeconds(3), SyncPolicy.Fail);
        await users.UpdateAsync("u", new UserUpdate { FirstName = "Ann" }, Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal("PATCH /facts/users/u HTTP/1.1", request.Line);
        Assert.Equal("3", request.Header("X-Wait-Timeout"));
        Assert.Equal("fail", request.Header("X-Timeout-Policy"));
    }
}
