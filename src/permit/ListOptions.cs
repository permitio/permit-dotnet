using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Which page of a list to read, and how many items it has. A list with filters has options of its
/// own that add them.
/// </summary>
/// <remarks>
/// <para>
/// A method that reads all pages starts at <see cref="Page"/>. It asks for the largest page that
/// the API gives, unless <see cref="PerPage"/> says another size.
/// </para>
/// <para>
/// If the list changes during the loop, an item can be missing or come twice. If the loop itself
/// adds or deletes items, collect them first, for example with <c>ToListAsync</c>.
/// </para>
/// </remarks>
public record ListOptions
{
    /// <summary>The number of the page. The first one is 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>
    /// How many items to ask for. The most is 100, and 1,000 for role assignments, but 100 for
    /// those of <see cref="Permit.ListLocalRoleAssignmentsAsync"/>. If it is null, the API returns
    /// 30 items per page. To read every item, use a method that reads all pages, such as
    /// <see cref="UsersService.ListAllAsync"/>.
    /// </summary>
    public int? PerPage { get; init; }

    /// <summary>Adds the filters of a list to its query.</summary>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    internal virtual void AddFilters(Query query) { }
}
