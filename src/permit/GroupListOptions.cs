using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>Which groups to list, and which page of them.</summary>
public sealed record GroupListOptions : ListOptions
{
    /// <summary>Lists only the groups of the tenant with this key or ID.</summary>
    public string? Tenant { get; init; }

    /// <summary>
    /// Lists only the groups of the resource type with this key or ID, such as <c>group</c>. The
    /// API answers with status 400 if the type has no role <c>member</c>, for example after its
    /// last group was deleted.
    /// </summary>
    public string? Resource { get; init; }

    /// <summary>
    /// Lists only groups whose key has this text, in upper or lower case. A <c>*</c> stands for any
    /// text, and the whole key then has to match: <c>eu-*</c> finds the keys that start with
    /// <c>eu-</c>.
    /// </summary>
    public string? Search { get; init; }

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("tenant", Tenant)
            .AddFilter("resource", Resource)
            .AddFilter("search", Search);
}
