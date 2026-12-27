using System.Globalization;
using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Which audit logs to list, and which page of them. An audit log has to match every filter that is
/// set. For a filter with several values, it has to match one of them.
/// </summary>
public sealed record AuditLogListOptions : ListOptions
{
    private static readonly long LastSecond = DateTimeOffset.MaxValue.ToUnixTimeSeconds();

    /// <summary>
    /// Lists the answers to this kind of question. Null is the same as
    /// <see cref="AuditLogQueryType.Check"/>: all checks but those of a bulk check in the cloud
    /// PDP. <see cref="AuditLogQueryType.None"/> lists these too, and every other kind.
    /// </summary>
    public AuditLogQueryType? QueryType { get; init; }

    /// <summary>
    /// Lists only the decisions with this result: true for allowed, or false for denied.
    /// </summary>
    public bool? Decision { get; init; }

    /// <summary>Lists only the decisions about the action with this key.</summary>
    /// <remarks>
    /// Use it only for a key without capital letters and hyphens. For another key, such as
    /// <c>createUser</c> or <c>read-all</c>, the API can return an empty list although there are
    /// decisions. The filter <c>read</c> can also find <c>Read</c> and <c>read-all</c>. To get
    /// exactly one action, compare the <see cref="AuditLogRead.Action"/> of each audit log.
    /// </remarks>
    public string? Action { get; init; }

    /// <summary>
    /// Lists only the decisions of the PDPs with this configuration, given by its ID.
    /// </summary>
    public string? PdpId { get; init; }

    /// <summary>Lists only the decisions in the tenant with this key.</summary>
    public string? Tenant { get; init; }

    /// <summary>
    /// Lists only the decisions from this time on. The API takes whole seconds, so the list starts
    /// with the second that the time is in.
    /// </summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>
    /// Lists only the decisions up to this time. The API takes whole seconds, so a time with a
    /// fraction of a second counts as the next whole second.
    /// </summary>
    /// <remarks>
    /// If one time range ends where the next one starts, a decision can be in both. Compare the
    /// <see cref="AuditLogRead.Id"/> of each audit log.
    /// </remarks>
    public DateTimeOffset? To { get; init; }

    /// <summary>
    /// Lists only the decisions about these types of resources, given by their keys, such as
    /// <c>document</c>. The API cannot list the decisions about one resource instance.
    /// </summary>
    public IReadOnlyList<string>? Resources { get; init; }

    /// <summary>
    /// Lists only the decisions about these users, given by their keys or email addresses.
    /// </summary>
    /// <remarks>
    /// The API searches for each text in the key, the email address and the name of a user. So the
    /// list can also have other users: <c>ann@acme.com</c> finds <c>joann@acme.com</c>. To get
    /// exactly these users, compare the <see cref="AuditLogRead.UserKey"/> of each audit log. For a
    /// text with fewer than 3 characters, the API can return an empty list although there are
    /// decisions.
    /// </remarks>
    public IReadOnlyList<string>? Users { get; init; }

    /// <summary>Returns the values for a log. The users show as [REDACTED].</summary>
    public override string ToString() =>
        new ModelText(nameof(AuditLogListOptions))
            .Add(nameof(Page), Page)
            .Add(nameof(PerPage), PerPage)
            .Add(nameof(PdpId), PdpId)
            .Redact(nameof(Users), Users)
            .Add(nameof(Decision), Decision)
            .Add(nameof(Resources), Resources)
            .Add(nameof(Tenant), Tenant)
            .Add(nameof(Action), Action)
            .Add(nameof(From), From)
            .Add(nameof(To), To)
            .Add(nameof(QueryType), QueryType)
            .ToString();

    internal override void AddFilters(Query query)
    {
        query
            .AddFilter("pdp_id", PdpId)
            .AddFilter("users", Users)
            .Add("decision", Decision is { } decision ? (decision ? "true" : "false") : null)
            .AddFilter("resources", Resources)
            .AddFilter("tenant", Tenant)
            .AddFilter("action", Action);
        AddTimes(query);
        query.AddFilter("query", QueryType?.Value);
    }

    /// <summary>
    /// Adds both ends of the time range. The API ignores the range if one end is missing or 0.
    /// </summary>
    private void AddTimes(Query query)
    {
        if (To < From)
        {
            throw new ArgumentException($"{nameof(To)} is before {nameof(From)}.");
        }
        if (From is null && To is null)
        {
            return;
        }
        var end = To ?? DateTimeOffset.MaxValue;
        var isWithinSecond = end.Ticks % TimeSpan.TicksPerSecond != 0;
        query
            .Add("timestamp_from", Seconds(From?.ToUnixTimeSeconds() ?? 0))
            .Add("timestamp_to", Seconds(end.ToUnixTimeSeconds() + (isWithinSecond ? 1 : 0)));
    }

    private static string Seconds(long time) =>
        Math.Clamp(time, 1, LastSecond).ToString(CultureInfo.InvariantCulture);
}
