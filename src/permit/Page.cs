using System.Globalization;

namespace PermitSDK;

/// <summary>One page of a list.</summary>
/// <typeparam name="T">The type of an item.</typeparam>
public sealed class Page<T>
{
    /// <summary>
    /// The items of this page, in the order of the API. A page after the last one has none.
    /// </summary>
    public IReadOnlyList<T> Items { get; init; } = [];

    /// <summary>The number of this page. The first one is 1.</summary>
    public int Number { get; init; } = 1;

    /// <summary>
    /// How many items all pages have together, or null if the API does not say it for this list.
    /// </summary>
    public long? TotalCount { get; init; }

    /// <summary>Returns the number of the page and its counts, without the items.</summary>
    public override string ToString()
    {
        var text = string.Create(
            CultureInfo.InvariantCulture,
            $"Page {Number} with {Items.Count} items"
        );
        return TotalCount is { } total
            ? string.Create(CultureInfo.InvariantCulture, $"{text} of {total}")
            : text;
    }
}
