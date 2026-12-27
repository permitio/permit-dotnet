using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>Which users to list, and which page of them.</summary>
public sealed record UserListOptions : ListOptions
{
    /// <summary>
    /// Lists only users whose key, email, first name or last name has this text, in upper or lower
    /// case.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>
    /// Where the text of <see cref="Search"/> has to be. If it is null, it can be anywhere, as with
    /// <see cref="Api.SearchOperator.Contains"/>.
    /// </summary>
    public SearchOperator? SearchOperator { get; init; }

    /// <summary>
    /// Lists only users who have the role with this key or ID in a tenant. Roles on resource
    /// instances do not count. An empty text lists the users who have no role at all, also none on
    /// a resource instance.
    /// </summary>
    public string? Role { get; init; }

    /// <summary>
    /// Whether the tenants of each user also hold the roles of the user on resource instances.
    /// </summary>
    public bool IncludeResourceInstanceRoles { get; init; }

    /// <summary>Returns the values for a log. The text to search for shows as [REDACTED].</summary>
    public override string ToString() =>
        new ModelText(nameof(UserListOptions))
            .Add(nameof(Page), Page)
            .Add(nameof(PerPage), PerPage)
            .Redact(nameof(Search), Search)
            .Add(nameof(SearchOperator), SearchOperator)
            .Add(nameof(Role), Role)
            .Add(nameof(IncludeResourceInstanceRoles), IncludeResourceInstanceRoles)
            .ToString();

    internal override void AddFilters(Query query)
    {
        query.AddFilter("search", Search).AddFilter("search_operator", SearchOperator?.Value);
        // For the API, an empty role is a filter of its own.
        _ = Role is "" ? query.Add("role", Role) : query.AddFilter("role", Role);
        query.Add("include_resource_instance_roles", IncludeResourceInstanceRoles ? "true" : null);
    }
}
