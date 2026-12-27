using PermitSDK.OpenAPI;
using PermitSDK.OpenAPI.Models;

namespace Documents;

/// <summary>Reviews what users ask for.</summary>
public sealed class AccessRequests(PermitClient api)
{
    public Task Approve(Guid request, string reviewer)
    {
        return api.Approve_access_requestAsync( // DOTNET-2-70
            request,
            "acme",
            reviewer,
            "main",
            "production",
            "requests",
            new AccessRequestReview { Role = "viewer", Reviewer_comment = "yes" }
        );
    }

    public Task CancelApproval(string approval)
    {
        return api.Cancel_operation_approvalAsync( // DOTNET-2-70
            approval,
            "main",
            "production",
            "approvals"
        );
    }
}
