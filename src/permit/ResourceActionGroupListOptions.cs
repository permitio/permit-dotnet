using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>Which action groups of a resource to list, and which page of them.</summary>
public sealed record ResourceActionGroupListOptions : ListOptions
{
    /// <summary>
    /// Lists only action groups whose <see cref="Api.ResourceActionGroupRead.Attributes"/> have
    /// all these values. Each value is a text, a number, true or false.
    /// </summary>
    /// <remarks>
    /// The API compares the text of the values, with the same case. So true also finds the text
    /// <c>"true"</c>, and 10 does not find a value that was saved as <c>10.0</c>. The client sends
    /// the double 10.0 as 10, so use <c>10.0m</c> to find <c>10.0</c>.
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>Returns the values for a log. The attributes show as [REDACTED].</summary>
    public override string ToString() =>
        new ModelText(nameof(ResourceActionGroupListOptions))
            .Add(nameof(Page), Page)
            .Add(nameof(PerPage), PerPage)
            .Redact(nameof(Attributes), Attributes)
            .ToString();

    internal override void AddFilters(Query query) => query.AddAttributes(Attributes);
}
