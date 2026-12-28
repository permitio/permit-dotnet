using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Which access requests <c>permit.Elements</c> lists, and which page of them. A filter that is
/// null keeps all, but some configurations need <see cref="ResourceInstance"/>.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record ElementsAccessRequestListOptions : ListOptions
{
    /// <summary>Lists only requests with this status.</summary>
    public RequestStatus? Status { get; init; }

    /// <summary>
    /// Lists only requests in this tenant, given by its key or ID. The list has only requests in
    /// the tenant that the user logged in to, so another tenant gives a
    /// <see cref="PermitNotFoundException"/>.
    /// </summary>
    public string? Tenant { get; init; }

    /// <summary>Lists only requests for this role, given by its key or ID.</summary>
    public string? Role { get; init; }

    /// <summary>Lists only requests for this resource, given by its key or ID.</summary>
    public string? Resource { get; init; }

    /// <summary>
    /// Lists only requests for this resource instance, given by its ID or by its key without the
    /// resource, such as <c>doc-1</c>. A configuration for the instances of a resource needs it,
    /// and without it the call throws a <see cref="PermitApiException"/> with status 400. For a
    /// configuration for tenants, the API ignores it.
    /// </summary>
    public string? ResourceInstance { get; init; }

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("status", Status?.Value)
            .AddFilter("tenant", Tenant)
            .AddFilter("role", Role)
            .AddFilter("resource", Resource)
            .AddFilter("resource_instance_id", ResourceInstance);
}
