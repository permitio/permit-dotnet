using System.Runtime.CompilerServices;
using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The audit logs of an environment, which record the decisions of its PDPs. A decision appears
/// here some time after the PDP made it.
/// </summary>
/// <remarks>
/// An audit log has what the application sent to the PDP, such as the attributes of a user. Its
/// <c>ToString()</c> leaves these values out, and still shows keys.
/// </remarks>
/// <example>
/// <code>
/// var denied = new AuditLogListOptions
/// {
///     Users = ["anna"],
///     Decision = false,
///     From = DateTimeOffset.UtcNow.AddDays(-1),
/// };
/// await foreach (var log in permit.AuditLogs.ListAllAsync(denied))
/// {
///     Console.WriteLine($"{log.UserKey} may not {log.Action} a {log.ResourceType}");
/// }
/// </code>
/// </example>
public class AuditLogsService
{
    private readonly Caller caller;

    internal AuditLogsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected AuditLogsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Reads one page of the audit logs, with the newest first. Without options, these are the
    /// audit logs of the checks, but not of a bulk check in the cloud PDP. For those, set
    /// <see cref="AuditLogListOptions.QueryType"/> to <see cref="AuditLogQueryType.None"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The API gives only the first 10,000 audit logs of a list. It answers a page that would end
    /// after them with status 400. To read others, set <see cref="AuditLogListOptions.From"/> and
    /// <see cref="AuditLogListOptions.To"/>.
    /// </para>
    /// <para>The <see cref="Page{T}.TotalCount"/> can be an estimate.</para>
    /// </remarks>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">
    /// A filter is blank or has no values, or the time range ends before it starts.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<AuditLogRead>> ListAsync(
        AuditLogListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.AuditLogs.List),
            options,
            AuditLogRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all audit logs that match, with the newest first. Without options, these are the
    /// audit logs of the checks, but not of a bulk check in the cloud PDP, as in
    /// <see cref="ListAsync"/>. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The API gives only the first 10,000 audit logs of a list. With more than 9,900 of them, the
    /// loop returns those that it can read, and then throws a <see cref="PermitApiException"/> with
    /// status 400. To read them all, set <see cref="AuditLogListOptions.From"/> and
    /// <see cref="AuditLogListOptions.To"/> and read one time range after the other. A
    /// <see cref="ListOptions.PerPage"/> that does not divide 10,000 ends the loop earlier.
    /// </para>
    /// <para>
    /// The loop returns no audit log twice. One can be missing if it arrives while the loop runs,
    /// or if others have the same time, such as those of one bulk check.
    /// </para>
    /// </remarks>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The audit logs.</returns>
    /// <exception cref="ArgumentException">
    /// A filter is blank or has no values, or the time range ends before it starts.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<AuditLogRead> ListAllAsync(
        AuditLogListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        WithoutRepeats(
            caller.ListAllAsync(
                new Call(Routes.AuditLogs.List),
                options,
                AuditLogRead.ReadJson,
                cancellationToken: cancellationToken
            ),
            cancellationToken
        );

    /// <summary>Reads an audit log with the decision log of the policy engine.</summary>
    /// <remarks>
    /// For a short time, the API can have no such audit log here although <see cref="ListAsync"/>
    /// has returned it. Then try again.
    /// </remarks>
    /// <param name="auditLogId">The ID of the audit log.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The audit log.</returns>
    /// <exception cref="ArgumentException">
    /// The ID cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such audit log.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AuditLogDetailedRead> GetAsync(
        string auditLogId,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.AuditLogs.Get, auditLogId),
            AuditLogDetailedRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Leaves out the audit logs that the loop has returned. The newest come first, so each new one
    /// moves the others back, some of them to a page that the loop has not read yet.
    /// </summary>
    private static async IAsyncEnumerable<AuditLogRead> WithoutRepeats(
        IAsyncEnumerable<AuditLogRead> logs,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        var returned = new HashSet<string>(StringComparer.Ordinal);
        await foreach (var log in logs.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (returned.Add(log.Id))
            {
                yield return log;
            }
        }
    }
}
