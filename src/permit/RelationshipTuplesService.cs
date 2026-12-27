using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The relationship tuples of an environment. A tuple connects two resource instances with a
/// relation: the subject <c>folder:finance</c> is the <c>parent</c> of the object
/// <c>document:report-7</c>. For the relations themselves, see
/// <see cref="ResourceRelationsService"/>.
/// </summary>
/// <example>
/// <code>
/// await permit.RelationshipTuples.CreateAsync(
///     new RelationshipTupleCreate
///     {
///         Subject = "folder:finance",
///         Relation = "parent",
///         ObjectKey = "document:report-7",
///         Tenant = "acme",
///     }
/// );
///
/// var inFolder = new RelationshipTupleListOptions { Subject = "folder:finance" };
/// await foreach (var tuple in permit.RelationshipTuples.ListAllAsync(inFolder))
/// {
///     Console.WriteLine($"{tuple.Subject} is the {tuple.Relation} of {tuple.ObjectKey}");
/// }
/// </code>
/// </example>
public class RelationshipTuplesService
{
    private readonly Caller caller;

    internal RelationshipTuplesService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected RelationshipTuplesService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Returns a service for <see cref="CreateAsync"/>, for which the PDP waits until the tuple
    /// reaches it. Its other methods throw <see cref="InvalidOperationException"/>. This service
    /// does not change.
    /// </summary>
    /// <param name="timeout">
    /// The longest wait, from zero, which asks for none, to a day. It comes on top of the time
    /// limit of the call.
    /// </param>
    /// <param name="policy">
    /// What happens if the tuple takes longer. If it is null,
    /// <see cref="PermitClientOptions.SyncPolicy"/> decides.
    /// </param>
    /// <returns>A service that shares the connections of this one.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The wait or the policy is not valid.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The client was created without <see cref="PermitClientOptions.FactsViaPdp"/>.
    /// </exception>
    public virtual RelationshipTuplesService WithWaitForSync(
        TimeSpan timeout,
        SyncPolicy? policy = null
    ) => new(caller.WithWaitForSync(timeout, policy));

    /// <summary>Reads one page of the relationship tuples.</summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The page. It has no items if a filter names something that does not exist.
    /// </returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<RelationshipTupleRead>> ListAsync(
        RelationshipTupleListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.RelationshipTuples.List),
            options,
            RelationshipTupleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all relationship tuples that match. Only a loop over them sends requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The tuples.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<RelationshipTupleRead> ListAllAsync(
        RelationshipTupleListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.RelationshipTuples.List),
            options,
            RelationshipTupleRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Reads one page of the relationship tuples, with the details of the subject, the relation,
    /// the object and the tenant of each.
    /// </summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The page. It has no items if a filter names something that does not exist.
    /// </returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<RelationshipTupleDetailedRead>> ListDetailedAsync(
        RelationshipTupleListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.RelationshipTuples.ListDetailed),
            WithoutCount(options),
            RelationshipTupleDetailedRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all relationship tuples that match, with the details of the subject, the relation,
    /// the object and the tenant of each. Only a loop over them sends requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The tuples.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<RelationshipTupleDetailedRead> ListAllDetailedAsync(
        RelationshipTupleListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.RelationshipTuples.ListDetailed),
            WithoutCount(options),
            RelationshipTupleDetailedRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Creates a relationship tuple, or returns the one that exists already. This call can wait,
    /// see <see cref="WithWaitForSync"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A resource instance that does not exist is created too, unless it is given by its ID. If
    /// only one of the two exists, the other is created in its tenant, so give that tenant or none.
    /// If neither exists, the tuple needs a tenant. The returned tuple names the tenant.
    /// </para>
    /// <para>
    /// Name a resource instance by its type and key, such as <c>document:budget</c>, or by its ID
    /// alone. The API takes an ID after a type for a key, and can create an instance with that key.
    /// </para>
    /// </remarks>
    /// <param name="tuple">The tuple to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The tuple as the API stored it.</returns>
    /// <exception cref="PermitNotFoundException">
    /// The two resources do not have such a relation, there is no such resource or tenant, or
    /// neither instance exists and the tuple has no tenant.
    /// </exception>
    /// <exception cref="PermitException">
    /// The call failed, for example with status 400 because the two instances are in different
    /// tenants.
    /// </exception>
    public virtual Task<RelationshipTupleRead> CreateAsync(
        RelationshipTupleCreate tuple,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.RelationshipTuples.Create).WithBody(
                tuple,
                RelationshipTupleCreate.WriteJson
            ),
            RelationshipTupleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes a relationship tuple. If both instances exist but the tuple does not, this does
    /// nothing.
    /// </summary>
    /// <param name="tuple">The tuple to delete.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="PermitNotFoundException">
    /// There is no such subject, relation or object.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        RelationshipTupleDelete tuple,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.RelationshipTuples.Delete).WithBody(
                tuple,
                RelationshipTupleDelete.WriteJson
            ),
            cancellationToken
        );

    /// <summary>
    /// Creates relationship tuples, and the resource instances that do not exist, as
    /// <see cref="CreateAsync"/> does. Tuples that exist already stay as they are. If the call
    /// fails with an error of the API, it creates nothing.
    /// </summary>
    /// <param name="tuples">
    /// The tuples, from one to 1,000. If neither instance of a tuple exists, it needs the key of a
    /// tenant, because the API does not take an ID here.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">The list is empty.</exception>
    /// <exception cref="PermitNotFoundException">
    /// A tuple names a relation, a resource or a tenant that does not exist, or the ID of an
    /// instance that does not exist.
    /// </exception>
    /// <exception cref="PermitValidationException">There are more than 1,000 tuples.</exception>
    /// <exception cref="PermitException">
    /// The call failed, for example with status 400 because the two instances of a tuple are in
    /// different tenants, or because neither exists and the tuple has no tenant.
    /// </exception>
    public virtual Task BulkCreateAsync(
        IReadOnlyList<RelationshipTupleCreate> tuples,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.RelationshipTuples.BulkCreate).WithItems(
                tuples,
                ListBodies.RelationshipTupleCreateBulkOperation
            ),
            cancellationToken
        );

    /// <summary>
    /// Deletes relationship tuples. Tuples that do not exist between two instances that do are
    /// skipped.
    /// </summary>
    /// <param name="tuples">The tuples, from one to 1,000.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">The list is empty.</exception>
    /// <exception cref="PermitNotFoundException">
    /// A tuple names a subject, a relation or an object that does not exist. The call then deletes
    /// nothing.
    /// </exception>
    /// <exception cref="PermitValidationException">There are more than 1,000 tuples.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task BulkDeleteAsync(
        IReadOnlyList<RelationshipTupleDelete> tuples,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.RelationshipTuples.BulkDelete).WithItems(
                tuples,
                ListBodies.RelationshipTupleDeleteBulkOperation
            ),
            cancellationToken
        );

    /// <summary>The detailed lists always have a total count, and no parameter for it.</summary>
    private static RelationshipTupleListOptions? WithoutCount(
        RelationshipTupleListOptions? options
    ) => options is null ? null : options with { IncludeTotalCount = false };
}
