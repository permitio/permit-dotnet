using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>Which user invites to list, and which page of them.</summary>
public sealed record UserInviteListOptions : ListOptions
{
    /// <summary>
    /// Lists only invites whose email, user key, first name or last name has this text, in upper or
    /// lower case. In it, <c>%</c> stands for any text and <c>_</c> for any one character. To find
    /// one of these or a <c>\</c> itself, put a <c>\</c> before it.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>
    /// Lists only invites for the role with this key or ID. If several roles have the key, for
    /// example those of two resources, the API takes only one of them. Use the ID then.
    /// </summary>
    public string? Role { get; init; }

    /// <summary>Lists only invites to the tenant with this key or ID.</summary>
    public string? Tenant { get; init; }

    /// <summary>Returns the values for a log. The text to search for shows as [REDACTED].</summary>
    public override string ToString() =>
        new ModelText(nameof(UserInviteListOptions))
            .Add(nameof(Page), Page)
            .Add(nameof(PerPage), PerPage)
            .Redact(nameof(Search), Search)
            .Add(nameof(Role), Role)
            .Add(nameof(Tenant), Tenant)
            .ToString();

    internal override void AddFilters(Query query) =>
        query.AddFilter("search", Search).AddFilter("role", Role).AddFilter("tenant", Tenant);
}
