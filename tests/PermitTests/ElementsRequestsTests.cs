using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

/// <summary>The calls of <c>permit.Elements</c> that act as a logged-in user.</summary>
public class ElementsRequestsTests
{
    private const string Requests = "/v2/elements/p/e/config/c%20c/access_requests";
    private const string Approvals = "/v2/elements/p/e/config/c%20c/operation_approval";

    private static readonly string Request = Calls.SampleOf("AccessRequestRead");
    private static readonly string Approval = Calls.SampleOf("OperationApprovalRead");
    private static readonly string ListedRequest = Calls.SampleOf("AccessRequestListItem");
    private static readonly string ListedApproval = Calls.SampleOf("OperationApprovalListItem");
    private static readonly Secret Token = new("canary-session");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Lists_access_requests()
    {
        var options = new ElementsAccessRequestListOptions
        {
            Status = RequestStatus.Approved,
            Tenant = "a b",
            Role = "admin",
            Resource = "document",
            ResourceInstance = "doc-1",
            Page = 2,
            PerPage = 5,
        };
        var request = await SentAsync(PageOf(ListedRequest, 7), async elements =>
        {
            var page = await elements.ListAccessRequestsAsync("c c", Token, options, Stop);
            Assert.Equal((2, 7L), (page.Number, page.TotalCount));
            return Assert.Single(page.Items).Id;
        });
        Assert.Equal(
            $"GET {Requests}?status=approved&tenant=a%20b&role=admin&resource=document"
                + "&resource_instance_id=doc-1&page=2&per_page=5 HTTP/1.1",
            request.Line
        );
    }

    [Fact]
    public async Task Lists_all_access_requests()
    {
        using var server = new RawServer(
            RawServer.Status(200, PageOf(ListedRequest, 1)),
            RawServer.Status(200, """{"data": []}""")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ElementsAccessRequestListOptions { Tenant = "acme" };
        var requests = permit.Elements.ListAllAccessRequestsAsync("c c", Token, options, Stop);
        Assert.Equal("text", Assert.Single(await requests.ToListAsync(Stop)).Id);
        Assert.Equal(
            [
                $"GET {Requests}?tenant=acme&page=1&per_page=100 HTTP/1.1",
                $"GET {Requests}?tenant=acme&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
        Assert.All(server.Requests, AssertSentAsUser);
    }

    [Fact]
    public async Task Reads_an_access_request()
    {
        var request = await SentAsync(Request, async elements =>
            (await elements.GetAccessRequestAsync("c c", Token, "r r", Stop)).Id
        );
        Assert.Equal($"GET {Requests}/r%20r HTTP/1.1", request.Line);
    }

    [Fact]
    public async Task Creates_an_access_request()
    {
        var create = new AccessRequestUserCreate
        {
            Details = new AccessRequestCreateDetails { Tenant = "acme", Role = "admin" },
            Reason = "on call",
        };
        var request = await SentAsync(Request, async elements =>
            (await elements.CreateAccessRequestAsync("c c", Token, create, Stop)).Id
        );
        Assert.Equal($"POST {Requests} HTTP/1.1", request.Line);
        Assert.Equal(
            """{"access_request_details":{"role":"admin","tenant":"acme"},"reason":"on call"}""",
            request.Body
        );
    }

    [Fact]
    public async Task Approves_an_access_request()
    {
        var review = new AccessRequestReview { ReviewerComment = "yes" };
        var request = await SentAsync(Request, async elements =>
            (await elements.ApproveAccessRequestAsync("c c", Token, "r r", review, Stop)).Id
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
        var error = await Assert.ThrowsAsync<ArgumentException>("review", () =>
            permit.Elements.ApproveAccessRequestAsync("c", Token, "r", review, Stop)
        );
        Assert.Contains(
            "permit.Elements.UpdateAccessRequestReviewerAsync",
            error.Message,
            StringComparison.Ordinal
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Denies_an_access_request()
    {
        var review = new AccessRequestReviewDeny { ReviewerComment = "no" };
        var request = await SentAsync(Request, async elements =>
            (await elements.DenyAccessRequestAsync("c c", Token, "r r", review, Stop)).Id
        );
        Assert.Equal($"PUT {Requests}/r%20r/deny HTTP/1.1", request.Line);
        Assert.Equal("""{"reviewer_comment":"no"}""", request.Body);
    }

    [Fact]
    public async Task Cancels_an_access_request()
    {
        var request = await SentAsync(Request, async elements =>
            (await elements.CancelAccessRequestAsync("c c", Token, "r r", Stop)).Id
        );
        Assert.Equal($"PUT {Requests}/r%20r/cancel HTTP/1.1", request.Line);
        Assert.Equal("", request.Body);
    }

    [Fact]
    public async Task Changes_the_role_of_an_access_request()
    {
        var review = new AccessRequestReview { Role = "viewer", ReviewerComment = "less" };
        var request = await SentAsync(Request, async elements =>
            (await elements.UpdateAccessRequestReviewerAsync("c c", Token, "r r", review, Stop)).Id
        );
        Assert.Equal($"PATCH {Requests}/r%20r/reviewer HTTP/1.1", request.Line);
        Assert.Equal("""{"reviewer_comment":"less","role":"viewer"}""", request.Body);
    }

    [Fact]
    public async Task Lists_operation_approvals()
    {
        var options = new OperationApprovalListOptions
        {
            Status = RequestStatus.Denied,
            Resource = "document",
            ResourceInstance = "doc-1",
            Page = 3,
        };
        var request = await SentAsync(PageOf(ListedApproval, 7), async elements =>
        {
            var page = await elements.ListOperationApprovalsAsync("c c", Token, options, Stop);
            Assert.Equal((3, 7L), (page.Number, page.TotalCount));
            return Assert.Single(page.Items).Id;
        });
        Assert.Equal(
            $"GET {Approvals}?status=denied&resource=document&resource_instance=doc-1&page=3"
                + " HTTP/1.1",
            request.Line
        );
    }

    /// <summary>
    /// The API counts the approvals that the user cannot review, and leaves them out.
    /// </summary>
    [Fact]
    public async Task Lists_all_operation_approvals_past_an_empty_page()
    {
        var other = ListedApproval.Replace(
            "\"id\":\"text\"",
            "\"id\":\"other\"",
            StringComparison.Ordinal
        );
        using var server = new RawServer(
            RawServer.Status(200, PageOf(ListedApproval, 3)),
            RawServer.Status(200, PageOf("", 3)),
            RawServer.Status(200, PageOf(other, 3)),
            RawServer.Status(200, PageOf("", 3))
        );
        using var permit = Calls.ClientOf(server);
        var options = new OperationApprovalListOptions { PerPage = 1 };
        var approvals = permit.Elements.ListAllOperationApprovalsAsync("c c", Token, options, Stop);
        Assert.Equal(
            ["text", "other"],
            (await approvals.ToListAsync(Stop)).Select(approval => approval.Id)
        );
        Assert.Equal(
            Enumerable
                .Range(1, 4)
                .Select(page => $"GET {Approvals}?page={page}&per_page=1 HTTP/1.1"),
            server.Requests.Select(request => request.Line)
        );
        Assert.All(server.Requests, AssertSentAsUser);
    }

    [Fact]
    public async Task Reads_an_operation_approval()
    {
        var request = await SentAsync(Approval, async elements =>
            (await elements.GetOperationApprovalAsync("c c", Token, "o o", Stop)).Id
        );
        Assert.Equal($"GET {Approvals}/o%20o HTTP/1.1", request.Line);
    }

    [Fact]
    public async Task Creates_an_operation_approval()
    {
        var create = new OperationApprovalUserCreate
        {
            Details = new OperationApprovalCreateDetails { Tenant = "acme", Resource = "document" },
        };
        var request = await SentAsync(Approval, async elements =>
            (await elements.CreateOperationApprovalAsync("c c", Token, create, Stop)).Id
        );
        Assert.Equal($"POST {Approvals} HTTP/1.1", request.Line);
        Assert.Equal(
            """{"access_request_details":{"resource":"document","tenant":"acme"}}""",
            request.Body
        );
    }

    [Fact]
    public async Task Approves_an_operation_approval()
    {
        var review = new OperationApprovalReview { ReviewerComment = "yes" };
        var request = await SentAsync(Approval, async elements =>
            (await elements.ApproveOperationApprovalAsync("c c", Token, "o o", review, Stop)).Id
        );
        Assert.Equal($"PUT {Approvals}/o%20o/approve HTTP/1.1", request.Line);
        Assert.Equal("""{"reviewer_comment":"yes"}""", request.Body);
    }

    [Fact]
    public async Task Denies_an_operation_approval()
    {
        var review = new OperationApprovalReview { ReviewerComment = "no" };
        var request = await SentAsync(Approval, async elements =>
            (await elements.DenyOperationApprovalAsync("c c", Token, "o o", review, Stop)).Id
        );
        Assert.Equal($"PUT {Approvals}/o%20o/deny HTTP/1.1", request.Line);
        Assert.Equal("""{"reviewer_comment":"no"}""", request.Body);
    }

    [Fact]
    public async Task Cancels_an_operation_approval()
    {
        var request = await SentAsync(Approval, async elements =>
            (await elements.CancelOperationApprovalAsync("c c", Token, "o o", Stop)).Id
        );
        Assert.Equal($"PUT {Approvals}/o%20o/cancel HTTP/1.1", request.Line);
        Assert.Equal("", request.Body);
    }

    [Fact]
    public async Task Changes_the_comment_of_an_operation_approval()
    {
        var review = new OperationApprovalReview { ReviewerComment = "later" };
        var request = await SentAsync(Approval, async elements =>
            (
                await elements.UpdateOperationApprovalReviewerAsync(
                    "c c",
                    Token,
                    "o o",
                    review,
                    Stop
                )
            ).Id
        );
        Assert.Equal($"PATCH {Approvals}/o%20o/reviewer HTTP/1.1", request.Line);
        Assert.Equal("""{"reviewer_comment":"later"}""", request.Body);
    }

    [Theory]
    [InlineData(403, """{"message": "bad token canary-session"}""")]
    [InlineData(200, """{"id": ["canary-session"]}""")]
    [InlineData(200, "<html>canary-session</html>")]
    public async Task Hides_the_token_that_a_reply_repeats(int status, string reply)
    {
        using var logs = new Logs();
        using var server = new RawServer(RawServer.Status(status, reply));
        using var permit = new Permit(
            new PermitClientOptions
            {
                ApiKey = "synthetic-key",
                ApiUrl = server.Url,
                Project = "p",
                Environment = "e",
            },
            logs
        );
        var error = await Assert.ThrowsAnyAsync<PermitException>(() =>
            permit.Elements.GetAccessRequestAsync("c", Token, "r", Stop)
        );
        Assert.All(logs.Lines.Append($"{error}"), text =>
            Assert.DoesNotContain("canary", text, StringComparison.Ordinal)
        );
        AssertSentAsUser(Assert.Single(server.Requests));
    }

    [Theory]
    [InlineData("canary\nsession")]
    [InlineData("canary session")]
    [InlineData(" ")]
    public async Task Refuses_a_token_that_a_header_cannot_hold(string token)
    {
        using var server = new RawServer(RawServer.Status(200, Request));
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<ArgumentException>("elementsToken", () =>
            permit.Elements.GetAccessRequestAsync("c", new Secret(token), "r", Stop)
        );
        Assert.DoesNotContain("canary", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, server.Connections);
    }

    /// <summary>Without this, the call would go out with the API key.</summary>
    [Fact]
    public async Task Refuses_a_missing_token()
    {
        using var server = new RawServer(RawServer.Status(200, Request));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("elementsToken", () =>
            permit.Elements.GetAccessRequestAsync("c", null!, "r", Stop)
        );
        Assert.Throws<ArgumentNullException>("elementsToken", () =>
            permit.Elements.ListAllOperationApprovalsAsync("c", null!, null, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    private static string PageOf(string item, int count) =>
        $"{{\"data\":[{item}],\"total_count\":{count}}}";

    private static void AssertSentAsUser(RawServer.Request request) =>
        Assert.Equal("Bearer canary-session", request.Header("Authorization"));

    /// <summary>Returns the one request of a call, which returns the ID in the reply.</summary>
    private static async Task<RawServer.Request> SentAsync(
        string reply,
        Func<ElementsService, Task<string>> call
    )
    {
        using var server = new RawServer(RawServer.Status(200, reply));
        using var permit = Calls.ClientOf(server);
        Assert.Equal("text", await call(permit.Elements));
        var request = Assert.Single(server.Requests);
        AssertSentAsUser(request);
        return request;
    }
}
