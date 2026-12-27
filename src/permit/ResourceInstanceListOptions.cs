using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Which resource instances to list, and which page of them. An instance has to match every filter
/// that is set.
/// </summary>
public sealed record ResourceInstanceListOptions : ListOptions
{
    /// <summary>Lists only the instances in the tenant with this key or ID.</summary>
    public string? Tenant { get; init; }

    /// <summary>
    /// Lists only the instances of the resource with this key or ID, such as <c>document</c>.
    /// </summary>
    public string? Resource { get; init; }

    /// <summary>
    /// Lists only the instances with one of these keys or IDs. Give a key without its resource,
    /// such as <c>report-7</c>.
    /// </summary>
    /// <remarks>
    /// <see cref="ResourceInstancesService.ListAsync"/> and
    /// <see cref="ResourceInstancesService.ListAllAsync"/> also find each key that contains a
    /// value, in upper or lower case, and take up to 25 values. In a value, <c>%</c> stands for any
    /// text and <c>_</c> for any one character. To find one of these or a <c>\</c> itself, put a
    /// <c>\</c> before it. The detailed lists find only equal keys, and take up to 100 values.
    /// </remarks>
    public IReadOnlyList<string>? Search { get; init; }

    /// <summary>
    /// Whether to ask for <see cref="Page{T}.TotalCount"/>, which is null without this.
    /// <see cref="ResourceInstancesService.ListDetailedAsync"/> always returns it. The API marks
    /// its parameter for this as deprecated.
    /// </summary>
    public bool IncludeTotalCount { get; init; }

    /// <summary>Returns the values for a log.</summary>
    public override string ToString() =>
        new ModelText(nameof(ResourceInstanceListOptions))
            .Add(nameof(Page), Page)
            .Add(nameof(PerPage), PerPage)
            .Add(nameof(Tenant), Tenant)
            .Add(nameof(Resource), Resource)
            .Add(nameof(Search), Search)
            .Add(nameof(IncludeTotalCount), IncludeTotalCount)
            .ToString();

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("tenant", Tenant)
            .AddFilter("resource", Resource)
            .AddFilter("search", Search)
            .Add("include_total_count", IncludeTotalCount ? "true" : null);
}
