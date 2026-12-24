using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>Which role assignments of the PDP container to list, and which page of them.</summary>
public sealed record LocalRoleAssignmentListOptions : ListOptions
{
    /// <summary>Lists only the role assignments of the user with this key.</summary>
    public string? User { get; init; }

    /// <summary>Lists only the assignments of the role with this key.</summary>
    public string? Role { get; init; }

    /// <summary>Lists only the role assignments in the tenant with this key.</summary>
    public string? Tenant { get; init; }

    /// <summary>
    /// Lists only the role assignments on objects of the resource type with this key.
    /// </summary>
    public string? Resource { get; init; }

    /// <summary>
    /// Lists only the role assignments on this object, such as <c>document:report-7</c>.
    /// </summary>
    public string? ResourceInstance { get; init; }

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("user", User)
            .AddFilter("role", Role)
            .AddFilter("tenant", Tenant)
            .AddFilter("resource", Resource)
            .AddFilter("resource_instance", ResourceInstance);
}
