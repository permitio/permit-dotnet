using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Which role assignments to list, and which page of them. An assignment has to match every filter
/// that is set. For a filter with several values, it has to match one of them.
/// </summary>
public sealed record RoleAssignmentListOptions : ListOptions
{
    /// <summary>
    /// Lists only the assignments of these users. It takes the keys or IDs of up to 100 users.
    /// </summary>
    public IReadOnlyList<string>? Users { get; init; }

    /// <summary>
    /// Lists only the assignments of these roles. It takes the keys or IDs of up to 100 roles.
    /// </summary>
    public IReadOnlyList<string>? Roles { get; init; }

    /// <summary>
    /// Lists only the assignments in these tenants. It takes the keys or IDs of up to 100 tenants.
    /// </summary>
    public IReadOnlyList<string>? Tenants { get; init; }

    /// <summary>
    /// Lists only the assignments on instances of the resource with this key or ID, such as
    /// <c>document</c>.
    /// </summary>
    public string? Resource { get; init; }

    /// <summary>
    /// Lists only the assignments on this resource instance, such as <c>document:report-7</c>, or
    /// its ID. Set at most one tenant with it, because the API looks for the instance only in the
    /// last one.
    /// </summary>
    public string? ResourceInstance { get; init; }

    /// <summary>
    /// Whether to ask for <see cref="Page{T}.TotalCount"/>, which is null without this.
    /// <see cref="RoleAssignmentsService.ListDetailedAsync"/> always returns it. The API marks its
    /// parameter for this as deprecated.
    /// </summary>
    public bool IncludeTotalCount { get; init; }

    /// <summary>Returns the values for a log.</summary>
    public override string ToString() =>
        new ModelText(nameof(RoleAssignmentListOptions))
            .Add(nameof(Page), Page)
            .Add(nameof(PerPage), PerPage)
            .Add(nameof(Users), Users)
            .Add(nameof(Roles), Roles)
            .Add(nameof(Tenants), Tenants)
            .Add(nameof(Resource), Resource)
            .Add(nameof(ResourceInstance), ResourceInstance)
            .Add(nameof(IncludeTotalCount), IncludeTotalCount)
            .ToString();

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("user", Users)
            .AddFilter("role", Roles)
            .AddFilter("tenant", Tenants)
            .AddFilter("resource", Resource)
            .AddFilter("resource_instance", ResourceInstance)
            .Add("include_total_count", IncludeTotalCount ? "true" : null);
}
