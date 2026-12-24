using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>Which tenant roles to list, and which page of them.</summary>
public sealed record RoleListOptions : ListOptions
{
    /// <summary>
    /// Lists only roles whose name or key has this text, in upper or lower case. A <c>*</c> stands
    /// for any text, and the whole name or key then has to match: <c>eu-*</c> finds the roles whose
    /// name or key starts with <c>eu-</c>.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>
    /// Lists only roles whose <see cref="Api.RoleRead.Attributes"/> have all these values. Each
    /// value is a text, a number, true or false.
    /// </summary>
    /// <remarks>
    /// The API compares the text of the values, with the same case. So true also finds the text
    /// <c>"true"</c>, and 10 does not find a value that was saved as <c>10.0</c>. The client sends
    /// the double 10.0 as 10, so use <c>10.0m</c> to find <c>10.0</c>.
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>
    /// Whether to ask for <see cref="Page{T}.TotalCount"/>, which is null without this. The API
    /// marks its parameter for this as deprecated.
    /// </summary>
    public bool IncludeTotalCount { get; init; }

    /// <summary>Returns the values for a log. The attributes show as [REDACTED].</summary>
    public override string ToString() =>
        new ModelText(nameof(RoleListOptions))
            .Add(nameof(Page), Page)
            .Add(nameof(PerPage), PerPage)
            .Add(nameof(Search), Search)
            .Redact(nameof(Attributes), Attributes)
            .Add(nameof(IncludeTotalCount), IncludeTotalCount)
            .ToString();

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("search", Search)
            .AddAttributes(Attributes)
            .Add("include_total_count", IncludeTotalCount ? "true" : null);
}
