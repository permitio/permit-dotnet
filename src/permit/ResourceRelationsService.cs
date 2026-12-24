using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The relations of a resource to other resources, such as a folder that is the parent of a
/// document. A relation is defined on its object, which is the document in this example, and names
/// its subject.
/// </summary>
/// <example>
/// <code>
/// // A folder is the parent of a document.
/// await permit.ResourceRelations.CreateAsync(
///     "document",
///     new RelationCreate
///     {
///         Key = "parent",
///         Name = "Parent",
///         SubjectResource = "folder",
///     }
/// );
/// </code>
/// </example>
public class ResourceRelationsService
{
    private readonly Caller caller;

    internal ResourceRelationsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ResourceRelationsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the relations of a resource.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page, which is empty if there is no such resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<RelationRead>> ListAsync(
        string resource,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ResourceRelations.List, resource),
            options,
            RelationRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all relations of a resource. Only a loop over them sends requests.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The relations, or none if there is no such resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<RelationRead> ListAllAsync(
        string resource,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ResourceRelations.List, resource),
            options,
            RelationRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates a relation.</summary>
    /// <param name="resource">The key or ID of the resource that is the object.</param>
    /// <param name="relation">The relation to create, which names the subject.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The relation as the API stored it.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The resource already has a relation with this key.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or subject resource.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RelationRead> CreateAsync(
        string resource,
        RelationCreate relation,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRelations.Create, resource).WithBody(
                relation,
                RelationCreate.WriteJson
            ),
            RelationRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads a relation.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="relation">The key or ID of the relation.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The relation.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource or relation.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RelationRead> GetAsync(
        string resource,
        string relation,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRelations.Get, resource, relation),
            RelationRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes a relation, with the relationship tuples and the role derivations that use it. Users
    /// lose the access that they had through them.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="relation">The key or ID of the relation.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or relation, unless an earlier attempt of this call may have
    /// deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string resource,
        string relation,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRelations.Delete, resource, relation),
            cancellationToken
        );
}
