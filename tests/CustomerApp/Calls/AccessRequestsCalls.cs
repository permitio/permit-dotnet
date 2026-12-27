using PermitSDK;
using PermitSDK.Api;

internal static class AccessRequestsCalls
{
    public static async Task MakeAsync(AccessRequestsService accessRequests, CancellationToken stop)
    {
        AccessRequestRead approved = await accessRequests.ApproveAsync(
            "requests",
            "ada",
            "acme",
            "request-1",
            new AccessRequestReview { ReviewerComment = "ok" },
            stop
        );
        AccessRequestRead cancelled = await accessRequests.CancelAsync(
            "requests",
            "ada",
            "acme",
            "request-1",
            stop
        );
        AccessRequestRead created = await accessRequests.CreateAsync(
            "requests",
            "ada",
            "acme",
            new AccessRequestUserCreate
            {
                Details = new() { Role = "editor", Tenant = "acme" },
            },
            stop
        );
        AccessRequestRead denied = await accessRequests.DenyAsync(
            "requests",
            "ada",
            "acme",
            "request-1",
            new AccessRequestReviewDeny { ReviewerComment = "no" },
            stop
        );
        AccessRequestRead read = await accessRequests.GetAsync(
            "requests",
            "ada",
            "acme",
            "request-1",
            stop
        );
        IAsyncEnumerable<AccessRequestListItem> all = accessRequests.ListAllAsync(
            "requests",
            "ada",
            "acme",
            new AccessRequestListOptions(),
            stop
        );
        Page<AccessRequestListItem> page = await accessRequests.ListAsync(
            "requests",
            "ada",
            "acme",
            new AccessRequestListOptions(),
            stop
        );
        AccessRequestRead updatedReviewer = await accessRequests.UpdateReviewerAsync(
            "requests",
            "ada",
            "acme",
            "request-1",
            new AccessRequestReview { ReviewerComment = "ok" },
            stop
        );
    }
}
