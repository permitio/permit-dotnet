using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>Which users of a tenant to list, and which page of them.</summary>
public sealed record TenantUserListOptions : ListOptions
{
    /// <summary>
    /// Lists only users whose key, email, first name or last name has this text, in upper or lower
    /// case. In it, <c>%</c> stands for any text and <c>_</c> for any one character. To find one of
    /// these or a <c>\</c> itself, put a <c>\</c> before it.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>
    /// Lists only users who have the role with this key or ID in the tenant. Roles on resource
    /// instances do not count. An empty text lists the users who have no role at all, also none in
    /// another tenant or on a resource instance.
    /// </summary>
    public string? Role { get; init; }

    /// <summary>
    /// Whether the tenants of each user also hold the roles of the user on resource instances.
    /// </summary>
    public bool IncludeResourceInstanceRoles { get; init; }

    /// <summary>Returns the values for a log. The text to search for shows as [REDACTED].</summary>
    public override string ToString() =>
        new ModelText(nameof(TenantUserListOptions))
            .Add(nameof(Page), Page)
            .Add(nameof(PerPage), PerPage)
            .Redact(nameof(Search), Search)
            .Add(nameof(Role), Role)
            .Add(nameof(IncludeResourceInstanceRoles), IncludeResourceInstanceRoles)
            .ToString();

    internal override void AddFilters(Query query)
    {
        query.AddFilter("search", Search);
        // For the API, an empty role is a filter of its own.
        _ = Role is "" ? query.Add("role", Role) : query.AddFilter("role", Role);
        query.Add("include_resource_instance_roles", IncludeResourceInstanceRoles ? "true" : null);
    }
}
