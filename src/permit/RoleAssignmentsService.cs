using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The role assignments of an environment. An assignment gives a user a role in a tenant, or on one
/// resource instance.
/// </summary>
/// <remarks>
/// The first role in a tenant also makes the user a member of the tenant, and removing the last one
/// ends the membership.
/// </remarks>
/// <example>
/// <code>
/// var report = await permit.RoleAssignments.BulkAssignAsync([
///     new RoleAssignmentCreate { User = "anna", Role = "admin", Tenant = "acme" },
///     new RoleAssignmentCreate { User = "bob", Role = "viewer", Tenant = "acme" },
/// ]);
/// Console.WriteLine($"Created {report.AssignmentsCreated} assignments");
///
/// var inAcme = new RoleAssignmentListOptions { Tenants = ["acme"] };
/// await foreach (var assignment in permit.RoleAssignments.ListAllAsync(inAcme))
/// {
///     Console.WriteLine($"{assignment.User} is {assignment.Role}");
/// }
/// </code>
/// </example>
public class RoleAssignmentsService
{
    /// <summary>The role with which the API only adds the user to the tenant.</summary>
    private const string TenantAssociation = "__role_tenant_association";

    private readonly Caller caller;

    internal RoleAssignmentsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected RoleAssignmentsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Returns a service for <see cref="AssignAsync"/> and <see cref="UnassignAsync"/>, for which
    /// the PDP waits until the change reaches it. Its other methods throw
    /// <see cref="InvalidOperationException"/>. This service does not change.
    /// </summary>
    /// <param name="timeout">
    /// The longest wait, from zero, which asks for none, to a day. It comes on top of the time
    /// limit of the call.
    /// </param>
    /// <param name="policy">
    /// What happens if the change takes longer. If it is null,
    /// <see cref="PermitClientOptions.SyncPolicy"/> decides.
    /// </param>
    /// <returns>A service that shares the connections of this one.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The wait or the policy is not valid.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The client was created without <see cref="PermitClientOptions.FactsViaPdp"/>.
    /// </exception>
    public virtual RoleAssignmentsService WithWaitForSync(
        TimeSpan timeout,
        SyncPolicy? policy = null
    ) => new(caller.WithWaitForSync(timeout, policy));

    /// <summary>Reads one page of the role assignments.</summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page. It has no items if a user, a role or a tenant does not exist.</returns>
    /// <exception cref="ArgumentException">A filter is blank or has no values.</exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or resource instance to filter by.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<RoleAssignmentRead>> ListAsync(
        RoleAssignmentListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.RoleAssignments.List),
            options,
            RoleAssignmentRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all role assignments that match. Only a loop over them sends requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The assignments.</returns>
    /// <exception cref="ArgumentException">A filter is blank or has no values.</exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or resource instance to filter by.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<RoleAssignmentRead> ListAllAsync(
        RoleAssignmentListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.RoleAssignments.List),
            options,
            RoleAssignmentRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Reads one page of the role assignments, with the details of the user, the role, the tenant
    /// and the resource instance of each.
    /// </summary>
    /// <remarks>
    /// The API leaves an assignment out of its page if the user or the role no longer exists, but
    /// <see cref="Page{T}.TotalCount"/> has it. So a page can have fewer items than asked for, or
    /// none, before the end of the list.
    /// </remarks>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">A filter is blank or has no values.</exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or resource instance to filter by.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<RoleAssignmentDetailedRead>> ListDetailedAsync(
        RoleAssignmentListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.RoleAssignments.ListDetailed),
            WithoutCount(options),
            RoleAssignmentDetailedRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all role assignments that match, with the details of the user, the role, the tenant
    /// and the resource instance of each. Only a loop over them sends requests. The API leaves out
    /// an assignment if the user or the role no longer exists. <see cref="ListAllAsync"/> has it.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The assignments.</returns>
    /// <exception cref="ArgumentException">A filter is blank or has no values.</exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or resource instance to filter by.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<RoleAssignmentDetailedRead> ListAllDetailedAsync(
        RoleAssignmentListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.RoleAssignments.ListDetailed),
            WithoutCount(options),
            RoleAssignmentDetailedRead.ReadJson,
            countsMissing: true,
            cancellationToken
        );

    /// <summary>
    /// Assigns a role to a user, or returns the assignment that exists already. It needs a tenant,
    /// a resource instance or both. With both, a resource instance that does not exist is created
    /// in the tenant, unless it is given by its ID. This call can wait, see
    /// <see cref="WithWaitForSync"/>.
    /// </summary>
    /// <remarks>
    /// Name a resource instance by its type and key, such as <c>document:budget</c>, or by its ID
    /// alone. The API takes an ID after a type for a key, and can create an instance with that key.
    /// </remarks>
    /// <param name="assignment">The assignment to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The assignment as the API stored it.</returns>
    /// <exception cref="PermitConflictException">
    /// The resource instance is in another tenant, or another call for the same assignment runs at
    /// the same moment.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such user, role, tenant or resource instance.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RoleAssignmentRead> AssignAsync(
        RoleAssignmentCreate assignment,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.RoleAssignments.Assign).WithBody(
            assignment,
            RoleAssignmentCreate.WriteJson
        );
        return caller.SendAsync(
            Assigning(call, assignment.Role),
            RoleAssignmentRead.ReadJson,
            cancellationToken
        );
    }

    /// <summary>
    /// Removes a role from a user. This call can wait, see <see cref="WithWaitForSync"/>.
    /// </summary>
    /// <param name="assignment">The assignment to remove.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="PermitNotFoundException">
    /// The user does not have this role there. If the reply to a first attempt was lost, that
    /// attempt can also have removed it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task UnassignAsync(
        RoleAssignmentRemove assignment,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.RoleAssignments.Unassign).WithBody(
                assignment,
                RoleAssignmentRemove.WriteJson
            ),
            cancellationToken
        );

    /// <summary>
    /// Assigns roles to users, as <see cref="AssignAsync"/> does. If the call fails with an error
    /// of the API, it assigns nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// With <see cref="MissingUserPolicy.Ignore"/>, the call succeeds even if it skips assignments.
    /// Compare the count in the report with the number of assignments. The report does not say
    /// which ones were skipped, and does not tell them from those that existed already. The API
    /// still creates the resource instances of skipped assignments, if they do not exist.
    /// </para>
    /// <para>
    /// The client sends the request again after a server error or a lost reply. The count is that
    /// of the last request, and leaves out what an earlier one assigned.
    /// </para>
    /// </remarks>
    /// <param name="assignments">
    /// The assignments, at least one. One on a resource instance that does not exist needs the key
    /// of a tenant, because the API does not take an ID here.
    /// </param>
    /// <param name="missingUsers">
    /// What happens to an assignment whose user does not exist: the call fails, skips it or creates
    /// the user. If it is null, the call fails, as with <see cref="MissingUserPolicy.Fail"/>. With
    /// <see cref="MissingUserPolicy.Create"/>, name the users by their keys: the API takes the ID
    /// of a user who does not exist for the key of a new user.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>How many assignments are new. Those that existed already do not count.</returns>
    /// <exception cref="ArgumentException">There is no assignment.</exception>
    /// <exception cref="PermitConflictException">
    /// A resource instance is in another tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// There are more assignments than the API allows in one call, or the API key may not assign
    /// roles.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such role or tenant, no resource instance with the given ID, or no such user.
    /// </exception>
    /// <exception cref="PermitException">
    /// The call failed, for example with status 400 because there is no resource instance with the
    /// given key, and the assignment has no tenant.
    /// </exception>
    public virtual Task<BulkRoleAssignmentReport> BulkAssignAsync(
        IReadOnlyList<RoleAssignmentCreate> assignments,
        MissingUserPolicy? missingUsers = null,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.RoleAssignments.BulkAssign)
        {
            Query = new Query().Add("missing_user_policy", missingUsers?.Value),
        };
        return caller.SendAsync(
            call.WithItems(
                assignments,
                JsonOutput.List<RoleAssignmentCreate>(RoleAssignmentCreate.WriteJson)
            ),
            BulkRoleAssignmentReport.ReadJson,
            cancellationToken
        );
    }

    /// <summary>
    /// Removes roles from users. Assignments that do not exist are skipped, and the call still
    /// succeeds. Compare the count in the report with the number of assignments. The report does
    /// not say which ones were skipped.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An assignment on a resource instance is skipped only if the instance exists. Deleting an
    /// instance also removes the roles on it, so leave out assignments on deleted instances.
    /// </para>
    /// <para>
    /// The client sends the request again after a server error or a lost reply. The count is that
    /// of the last request, and leaves out what an earlier one removed.
    /// </para>
    /// </remarks>
    /// <param name="assignments">The assignments, at least one.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>How many assignments were removed.</returns>
    /// <exception cref="ArgumentException">There is no assignment.</exception>
    /// <exception cref="PermitForbiddenException">
    /// There are more assignments than the API allows in one call, or the API key may not remove
    /// roles.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// A resource instance does not exist in the tenant of its assignment. The call then removes
    /// nothing.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<BulkRoleUnassignmentReport> BulkUnassignAsync(
        IReadOnlyList<RoleAssignmentRemove> assignments,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.RoleAssignments.BulkUnassign).WithItems(
                assignments,
                JsonOutput.List<RoleAssignmentRemove>(RoleAssignmentRemove.WriteJson)
            ),
            BulkRoleUnassignmentReport.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns a call that assigns a role, with the retry rule for this role. The API takes the
    /// same assignment twice, but answers 409 if it has to add a user to a tenant twice. A second
    /// request would then report the first one as a conflict.
    /// </summary>
    internal static Call Assigning(Call call, string role) =>
        role == TenantAssociation
            ? call with
            {
                Route = call.Route with { Retry = Retry.AfterRefusal },
            }
            : call;

    /// <summary>The detailed lists always have a total count, and no parameter for it.</summary>
    private static RoleAssignmentListOptions? WithoutCount(RoleAssignmentListOptions? options) =>
        options is null ? null : options with { IncludeTotalCount = false };
}
