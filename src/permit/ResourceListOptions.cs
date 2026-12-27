using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>Which resources to list, and which page of them.</summary>
public sealed record ResourceListOptions : ListOptions
{
    /// <summary>
    /// Lists only resources whose name or key has this text, in upper or lower case. A <c>*</c>
    /// stands for any text, and the whole name or key then has to match: <c>eu-*</c> finds the
    /// resources whose name or key starts with <c>eu-</c>.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>
    /// Lists only resources whose <see cref="Api.ResourceRead.TypeAttributes"/> have all these
    /// values. Each value is a text, a number, true or false.
    /// </summary>
    /// <remarks>
    /// The API compares the text of the values, with the same case. So true also finds the text
    /// <c>"true"</c>, and 10 does not find a value that was saved as <c>10.0</c>. The client sends
    /// the double 10.0 as 10, so use <c>10.0m</c> to find <c>10.0</c>.
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? TypeAttributes { get; init; }

    /// <summary>Whether to list the resources that Permit defines itself too.</summary>
    public bool IncludeBuiltIn { get; init; }

    /// <summary>
    /// Whether to ask for <see cref="Page{T}.TotalCount"/>, which is null without this. The API
    /// marks its parameter for this as deprecated.
    /// </summary>
    public bool IncludeTotalCount { get; init; }

    /// <summary>Returns the values for a log. The type attributes show as [REDACTED].</summary>
    public override string ToString() =>
        new ModelText(nameof(ResourceListOptions))
            .Add(nameof(Page), Page)
            .Add(nameof(PerPage), PerPage)
            .Add(nameof(Search), Search)
            .Redact(nameof(TypeAttributes), TypeAttributes)
            .Add(nameof(IncludeBuiltIn), IncludeBuiltIn)
            .Add(nameof(IncludeTotalCount), IncludeTotalCount)
            .ToString();

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("search", Search)
            .AddAttributes(TypeAttributes)
            .Add("include_built_in", IncludeBuiltIn ? "true" : null)
            .Add("include_total_count", IncludeTotalCount ? "true" : null);
}
