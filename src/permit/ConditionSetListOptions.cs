using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>Which condition sets to list, and which page of them.</summary>
public sealed record ConditionSetListOptions : ListOptions
{
    /// <summary>
    /// Lists only condition sets whose name or key has this text, in upper or lower case. In it,
    /// <c>%</c> stands for any text and <c>_</c> for any one character. To find one of these or a
    /// <c>\</c> itself, put a <c>\</c> before it.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>Lists only user sets, or only resource sets.</summary>
    public ConditionSetType? Type { get; init; }

    /// <summary>
    /// Whether to ask for <see cref="Page{T}.TotalCount"/>, which is null without this. The API
    /// marks its parameter for this as deprecated.
    /// </summary>
    public bool IncludeTotalCount { get; init; }

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("search", Search)
            .AddFilter("type", Type?.Value)
            .Add("include_total_count", IncludeTotalCount ? "true" : null);
}
