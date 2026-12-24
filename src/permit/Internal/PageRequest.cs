using System.Globalization;

namespace PermitSDK.Internal;

/// <summary>What to ask for in one page of a list.</summary>
/// <param name="Filters">The filters, which are the same for every page.</param>
/// <param name="Number">The number of the page, from 1.</param>
/// <param name="Size">The most items, or null for the default of the API.</param>
/// <param name="Limit">The largest size that the API allows for this list.</param>
internal sealed record PageRequest(Query Filters, int Number, int? Size, int Limit)
{
    /// <summary>Checks the options of a list, and returns the request for its first page.</summary>
    /// <param name="call">The call, with the parameters that every page has.</param>
    /// <param name="options">The options of the customer.</param>
    /// <exception cref="ArgumentException">An option or a filter is not valid.</exception>
    public static PageRequest First(Call call, ListOptions? options)
    {
        var limit = call.Route.PageLimit
            ?? throw new InvalidOperationException($"{call.Route.Operation} has no pages");
        options ??= new ListOptions();
        ArgumentOutOfRangeException.ThrowIfLessThan(options.Page, 1, "options.Page");
        if (options.PerPage is { } size)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(size, 1, "options.PerPage");
            ArgumentOutOfRangeException.ThrowIfGreaterThan(size, limit, "options.PerPage");
        }
        var filters = new Query(call.Query);
        options.AddFilters(filters);
        return new PageRequest(filters, options.Page, options.PerPage, limit);
    }

    /// <summary>Returns the query of the request.</summary>
    public Query ToQuery() =>
        new Query(Filters)
            .Add("page", Number.ToString(CultureInfo.InvariantCulture))
            .Add("per_page", Size?.ToString(CultureInfo.InvariantCulture));
}
