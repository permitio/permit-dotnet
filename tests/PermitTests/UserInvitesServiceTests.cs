using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class UserInvitesServiceTests
{
    private const string Invites = "/v2/facts/p/e/user_invites";

    private static readonly string Invite = Calls.SampleOf("UserInviteRead");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Invite}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new UserInviteListOptions
        {
            Page = 2,
            PerPage = 5,
            Search = "a b",
            Role = "admin",
            Tenant = "acme",
        };
        var page = await permit.UserInvites.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Id);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Invites}?search=a%20b&role=admin&tenant=acme&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Invite},{Invite}],\"total_count\":6}}"),
            RawServer.Status(200, "{\"data\":[],\"total_count\":6}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new UserInviteListOptions
        {
            Page = 3,
            PerPage = 2,
            Tenant = "acme",
        };
        var invites = await permit.UserInvites.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, invites.Count);
        Assert.Equal(
            [
                $"GET {Invites}?tenant=acme&page=3&per_page=2 HTTP/1.1",
                $"GET {Invites}?tenant=acme&page=4&per_page=2 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refuses_a_blank_filter()
    {
        using var server = new RawServer(RawServer.Status(200, "{\"data\":[],\"total_count\":0}"));
        using var permit = Calls.ClientOf(server);
        UserInviteListOptions[] blank =
        [
            new() { Search = "" },
            new() { Role = "" },
            new() { Tenant = " " },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.UserInvites.ListAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    /// <summary>The text to search for can be the name or the email of a person.</summary>
    [Fact]
    public void The_options_print_without_the_text_to_search_for()
    {
        var options = new UserInviteListOptions
        {
            PerPage = 5,
            Search = "ann@example.com",
            Role = "admin",
            Tenant = "acme",
        };
        Assert.Equal(
            "UserInviteListOptions { Page = 1, PerPage = 5, Search = [REDACTED], Role = admin,"
                + " Tenant = acme }",
            options.ToString()
        );
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Invite));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("invite", () =>
            permit.UserInvites.CreateAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("update", () =>
            permit.UserInvites.UpdateAsync("i", null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("approval", () =>
            permit.UserInvites.ApproveAsync("i", null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Creates_an_invite()
    {
        using var server = new RawServer(RawServer.Status(200, Invite));
        using var permit = Calls.ClientOf(server);
        var invite = await permit.UserInvites.CreateAsync(
            new UserInviteCreate
            {
                Email = "ann@example.com",
                FirstName = "Ann",
                LastName = null,
                Key = null,
                RoleId = "r",
                TenantId = "t",
                ResourceInstanceId = null,
                Status = UserInviteStatus.Pending,
            },
            Stop
        );
        Assert.Equal("text", invite.Id);
        const string Sent =
            """{"email":"ann@example.com","first_name":"Ann","key":null,"last_name":null"""
            + ""","resource_instance_id":null,"role_id":"r","status":"pending","tenant_id":"t"}""";
        var request = Assert.Single(server.Requests);
        Assert.Equal(($"POST {Invites} HTTP/1.1", Sent), (request.Line, request.Body));
    }

    [Fact]
    public async Task Reads_an_invite()
    {
        using var server = new RawServer(RawServer.Status(200, Invite));
        using var permit = Calls.ClientOf(server);
        var invite = await permit.UserInvites.GetAsync("a b", Stop);
        Assert.Equal("text", invite.Id);
        Assert.Equal($"GET {Invites}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_an_invite()
    {
        using var server = new RawServer(RawServer.Status(200, Invite));
        using var permit = Calls.ClientOf(server);
        var invite = await permit.UserInvites.UpdateAsync(
            "a b",
            new UserInviteUpdate
            {
                Email = "ann@example.com",
                FirstName = "Ann",
                LastName = null,
                Key = "ann",
                RoleId = "r",
                TenantId = "t",
                ResourceInstanceId = "i",
                Status = UserInviteStatus.Pending,
            },
            Stop
        );
        Assert.Equal("text", invite.Id);
        const string Sent =
            """{"email":"ann@example.com","first_name":"Ann","key":"ann","last_name":null"""
            + ""","resource_instance_id":"i","role_id":"r","status":"pending","tenant_id":"t"}""";
        var request = Assert.Single(server.Requests);
        Assert.Equal(($"PATCH {Invites}/a%20b HTTP/1.1", Sent), (request.Line, request.Body));
    }

    [Fact]
    public async Task Deletes_an_invite()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.UserInvites.DeleteAsync("a b", Stop);
        Assert.Equal($"DELETE {Invites}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Approves_an_invite()
    {
        using var server = new RawServer(RawServer.Status(200, Calls.SampleOf("UserRead")));
        using var permit = Calls.ClientOf(server);
        var user = await permit.UserInvites.ApproveAsync(
            "a b",
            new UserInviteApprove
            {
                Email = "ann@example.com",
                Key = "ann",
                Attributes = new Dictionary<string, object?> { ["level"] = 2 },
            },
            Stop
        );
        Assert.Equal("text", user.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Invites}/a%20b/approve HTTP/1.1", request.Line);
        Assert.Equal(
            """{"attributes":{"level":2},"email":"ann@example.com","key":"ann"}""",
            request.Body
        );
    }
}
