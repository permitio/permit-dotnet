using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class AccessRequestsServiceTests
{
    private const string Requests = "/v2/facts/p/e/access_requests/c%20c/user/u%20u/tenant/t%20t";

    private static readonly string Request = Calls.SampleOf("AccessRequestRead");
    private static readonly string Listed = Calls.SampleOf("AccessRequestListItem");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page()
    {
        var options = new AccessRequestListOptions
        {
            Status = RequestStatus.Pending,
            Role = "admin",
            Resource = "document",
            ResourceInstance = "doc-1",
            Page = 2,
            PerPage = 5,
        };
        var reply = $"{{\"data\":[{Listed}],\"total_count\":7}}";
        var request = await SentAsync(reply, async requests =>
        {
            var page = await requests.ListAsync("c c", "u u", "t t", options, Stop);
            Assert.Equal((2, 7L), (page.Number, page.TotalCount));
            return Assert.Single(page.Items).Id;
        });
        Assert.Equal(
            $"GET {Requests}?status=pending&role=admin&resource=document"
                + "&resource_instance_id=doc-1&page=2&per_page=5 HTTP/1.1",
            request.Line
        );
    }

    [Fact]
    public async Task Reads_all_pages()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Listed}]}}"),
            RawServer.Status(200, """{"data": []}""")
        );
        using var permit = Calls.ClientOf(server);
        var options = new AccessRequestListOptions { Role = "admin" };
        var requests = permit.AccessRequests.ListAllAsync("c c", "u u", "t t", options, Stop);
        Assert.Equal("text", Assert.Single(await requests.ToListAsync(Stop)).Id);
        Assert.Equal(
            [
                $"GET {Requests}?role=admin&page=1&per_page=100 HTTP/1.1",
                $"GET {Requests}?role=admin&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Reads_a_request()
    {
        var request = await SentAsync(Request, async requests =>
            (await requests.GetAsync("c c", "u u", "t t", "r r", Stop)).Id
        );
        Assert.Equal($"GET {Requests}/r%20r HTTP/1.1", request.Line);
    }

    [Fact]
    public async Task Creates_a_request()
    {
        var create = new AccessRequestUserCreate
        {
            Details = new AccessRequestCreateDetails { Tenant = "acme", Role = "admin" },
        };
        var request = await SentAsync(Request, async requests =>
            (await requests.CreateAsync("c c", "u u", "t t", create, Stop)).Id
        );
        Assert.Equal($"POST {Requests} HTTP/1.1", request.Line);
        Assert.Equal(
            """{"access_request_details":{"role":"admin","tenant":"acme"}}""",
            request.Body
        );
    }

    [Fact]
    public async Task Approves_a_request()
    {
        var review = new AccessRequestReview { ReviewerComment = "yes" };
        var request = await SentAsync(Request, async requests =>
            (await requests.ApproveAsync("c c", "u u", "t t", "r r", review, Stop)).Id
        );
        Assert.Equal($"PUT {Requests}/r%20r/approve HTTP/1.1", request.Line);
        Assert.Equal("""{"reviewer_comment":"yes"}""", request.Body);
    }

    [Fact]
    public async Task Refuses_an_approval_with_a_role()
    {
        using var server = new RawServer(RawServer.Status(200, Request));
        using var permit = Calls.ClientOf(server);
        var review = new AccessRequestReview { Role = "viewer" };
        await Assert.ThrowsAsync<ArgumentException>("review", () =>
            permit.AccessRequests.ApproveAsync("c", "u", "t", "r", review, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("review", () =>
            permit.AccessRequests.ApproveAsync("c", "u", "t", "r", null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Denies_a_request()
    {
        var review = new AccessRequestReviewDeny { ReviewerComment = "no" };
        var request = await SentAsync(Request, async requests =>
            (await requests.DenyAsync("c c", "u u", "t t", "r r", review, Stop)).Id
        );
        Assert.Equal($"PUT {Requests}/r%20r/deny HTTP/1.1", request.Line);
        Assert.Equal("""{"reviewer_comment":"no"}""", request.Body);
    }

    [Fact]
    public async Task Cancels_a_request()
    {
        var request = await SentAsync(Request, async requests =>
            (await requests.CancelAsync("c c", "u u", "t t", "r r", Stop)).Id
        );
        Assert.Equal($"PUT {Requests}/r%20r/cancel HTTP/1.1", request.Line);
        Assert.Equal("", request.Body);
    }

    [Fact]
    public async Task Changes_a_review()
    {
        var review = new AccessRequestReview { Role = "viewer", ReviewerComment = "less" };
        var request = await SentAsync(Request, async requests =>
            (await requests.UpdateReviewerAsync("c c", "u u", "t t", "r r", review, Stop)).Id
        );
        Assert.Equal($"PATCH {Requests}/r%20r/reviewer HTTP/1.1", request.Line);
        Assert.Equal("""{"reviewer_comment":"less","role":"viewer"}""", request.Body);
    }

    /// <summary>Returns the one request of a call, which returns the ID in the reply.</summary>
    private static async Task<RawServer.Request> SentAsync(
        string reply,
        Func<AccessRequestsService, Task<string>> call
    )
    {
        using var server = new RawServer(RawServer.Status(200, reply));
        using var permit = Calls.ClientOf(server);
        Assert.Equal("text", await call(permit.AccessRequests));
        var request = Assert.Single(server.Requests);
        Assert.Equal("Bearer synthetic-key", request.Header("Authorization"));
        return request;
    }
}
