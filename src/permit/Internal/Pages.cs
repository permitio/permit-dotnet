using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace PermitSDK.Internal;

/// <summary>A page, and the body that it came from.</summary>
internal readonly record struct PageReply<T>(Page<T> Page, ReadOnlyMemory<byte> Body);

/// <summary>Reads the pages of a list one after the other.</summary>
internal static class Pages
{
    /// <summary>
    /// Returns the items of all pages. Only a loop over them sends requests, one for each page that
    /// it reaches, and each loop starts again at the first page.
    /// </summary>
    /// <param name="first">The first page to read.</param>
    /// <param name="read">Reads a page. Each one is a call with a time limit of its own.</param>
    /// <param name="countsMissing">
    /// Whether the total count of the list has items that the API leaves out of its pages.
    /// </param>
    /// <param name="cancellationToken">Ends the loop.</param>
    public static async IAsyncEnumerable<T> ReadAll<T>(
        PageRequest first,
        Func<PageRequest, CancellationToken, Task<PageReply<T>>> read,
        bool countsMissing = false,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        var size = first.Size ?? first.Limit;
        byte[]? previous = null;
        var isRepeated = false;
        for (var request = first with { Size = size }; ; request = Next(request))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (page, body) = await read(request, cancellationToken).ConfigureAwait(false);
            if (page.Items.Count == 0)
            {
                // Only a page can say that the list is at its end. The counts of the API have had
                // several meanings, and a page can have fewer items than asked for before the end.
                if (countsMissing && (long)request.Number * size < page.TotalCount)
                {
                    continue;
                }
                yield break;
            }
            var hash = SHA256.HashData(body.Span);
            if (previous.AsSpan().SequenceEqual(hash))
            {
                // A route that ignores the page number gives the same page forever. But one page
                // that repeats can also mean that new items moved the others back by a page.
                if (isRepeated)
                {
                    yield break;
                }
                isRepeated = true;
                continue;
            }
            (previous, isRepeated) = (hash, false);
            foreach (var item in page.Items)
            {
                yield return item;
            }
        }
    }

    /// <summary>
    /// Reads a page. Some routes of the API give a list, and others an object with the list and a
    /// count.
    /// </summary>
    public static Page<T> Read<T>(JsonInput json, PageRequest request, JsonRead<T> read)
    {
        var readItems = JsonInput.List(read);
        if (json.IsList)
        {
            return new Page<T> { Items = readItems(json), Number = request.Number };
        }
        var page = json.Object("page");
        return new Page<T>
        {
            Items = page.Required("data", readItems),
            Number = request.Number,
            TotalCount = page.OptionalValue("total_count", JsonInput.Integer),
        };
    }

    private static PageRequest Next(PageRequest request) =>
        request with
        {
            Number = request.Number + 1,
        };
}
