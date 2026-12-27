using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Which operation approvals to list, and which page of them. A filter that is null keeps all.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record OperationApprovalListOptions : ListOptions
{
    /// <summary>Lists only approvals with this status.</summary>
    public RequestStatus? Status { get; init; }

    /// <summary>Lists only approvals for this resource, given by its key or ID.</summary>
    public string? Resource { get; init; }

    /// <summary>
    /// Lists only approvals for this resource instance, given by its ID or by its key without the
    /// resource, such as <c>doc-1</c>.
    /// </summary>
    public string? ResourceInstance { get; init; }

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("status", Status?.Value)
            .AddFilter("resource", Resource)
            .AddFilter("resource_instance", ResourceInstance);
}
