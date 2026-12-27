using PermitSDK;
using PermitSDK.Api;

internal static class ElementsCalls
{
    public static async Task MakeAsync(ElementsService elements, CancellationToken stop)
    {
        Secret token = new("synthetic");
        AccessRequestRead approvedAccessRequest = await elements.ApproveAccessRequestAsync(
            "requests",
            token,
            "request-1",
            new AccessRequestReview { ReviewerComment = "ok" },
            stop
        );
        OperationApprovalRead approvedOperationApproval =
            await elements.ApproveOperationApprovalAsync(
                "requests",
                token,
                "approval-1",
                new OperationApprovalReview { ReviewerComment = "ok" },
                stop
            );
        AccessRequestRead cancelledAccessRequest = await elements.CancelAccessRequestAsync(
            "requests",
            token,
            "request-1",
            stop
        );
        OperationApprovalRead cancelledOperationApproval =
            await elements.CancelOperationApprovalAsync("requests", token, "approval-1", stop);
        AccessRequestRead createdAccessRequest = await elements.CreateAccessRequestAsync(
            "requests",
            token,
            new AccessRequestUserCreate
            {
                Details = new() { Role = "editor", Tenant = "acme" },
            },
            stop
        );
        OperationApprovalRead createdOperationApproval =
            await elements.CreateOperationApprovalAsync(
                "requests",
                token,
                new OperationApprovalUserCreate
                {
                    Details = new() { Resource = "document", Tenant = "acme" },
                },
                stop
            );
        AccessRequestRead deniedAccessRequest = await elements.DenyAccessRequestAsync(
            "requests",
            token,
            "request-1",
            new AccessRequestReviewDeny { ReviewerComment = "no" },
            stop
        );
        OperationApprovalRead deniedOperationApproval = await elements.DenyOperationApprovalAsync(
            "requests",
            token,
            "approval-1",
            new OperationApprovalReview { ReviewerComment = "ok" },
            stop
        );
        AccessRequestRead readAccessRequest = await elements.GetAccessRequestAsync(
            "requests",
            token,
            "request-1",
            stop
        );
        OperationApprovalRead readOperationApproval = await elements.GetOperationApprovalAsync(
            "requests",
            token,
            "approval-1",
            stop
        );
        Page<AccessRequestListItem> pageOfAccessRequests = await elements.ListAccessRequestsAsync(
            "requests",
            token,
            new ElementsAccessRequestListOptions(),
            stop
        );
        IAsyncEnumerable<AccessRequestListItem> allAccessRequests =
            elements.ListAllAccessRequestsAsync(
                "requests",
                token,
                new ElementsAccessRequestListOptions(),
                stop
            );
        IAsyncEnumerable<OperationApprovalListItem> allOperationApprovals =
            elements.ListAllOperationApprovalsAsync(
                "requests",
                token,
                new OperationApprovalListOptions(),
                stop
            );
        Page<OperationApprovalListItem> pageOfOperationApprovals =
            await elements.ListOperationApprovalsAsync(
                "requests",
                token,
                new OperationApprovalListOptions(),
                stop
            );
        ElementsLogin loginAsUser = await elements.LoginAsUserAsync("ada", "acme", stop);
        AccessRequestRead updatedAccessRequestReviewer =
            await elements.UpdateAccessRequestReviewerAsync(
                "requests",
                token,
                "request-1",
                new AccessRequestReview { ReviewerComment = "ok" },
                stop
            );
        OperationApprovalRead updatedOperationApprovalReviewer =
            await elements.UpdateOperationApprovalReviewerAsync(
                "requests",
                token,
                "approval-1",
                new OperationApprovalReview { ReviewerComment = "ok" },
                stop
            );
    }
}
