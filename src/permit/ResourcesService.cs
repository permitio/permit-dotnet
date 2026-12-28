using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The resources of an environment. A resource is a type of object to protect, such as
/// <c>document</c>, with its actions, attributes, roles and relations.
/// </summary>
/// <example>
/// <code>
/// var document = await permit.Resources.CreateAsync(
///     new ResourceCreate
///     {
///         Key = "document",
///         Name = "Document",
///         Actions = new Dictionary&lt;string, ActionBlockEditable>
///         {
///             ["read"] = new() { Name = "Read" },
///             ["write"] = new() { Name = "Write" },
///         },
///     }
/// );
/// Console.WriteLine($"{document.Key} has {document.Actions.Count} actions");
/// </code>
/// </example>
public class ResourcesService
{
    private readonly Caller caller;

    internal ResourcesService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ResourcesService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Reads one page of the resources, without those that Permit defines itself unless the options
    /// ask for them.
    /// </summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">
    /// A filter is blank, or an attribute cannot have the value.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ResourceRead>> ListAsync(
        ResourceListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Resources.List),
            options,
            ResourceRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all resources that match, without those that Permit defines itself unless the
    /// options ask for them. Only a loop over them sends requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The resources.</returns>
    /// <exception cref="ArgumentException">
    /// A filter is blank, or an attribute cannot have the value.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ResourceRead> ListAllAsync(
        ResourceListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Resources.List),
            options,
            ResourceRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Creates a resource, with the actions, attributes, roles and relations that it names.
    /// </summary>
    /// <param name="resource">The resource to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The resource as the API stored it.</returns>
    /// <exception cref="PermitConflictException">
    /// There is already a resource or a tenant role with this key, or a resource with this URN. Or
    /// <see cref="RolesService.BulkReplaceAsync"/> has used the key for a role of a resource.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// The resource names another resource, a role or a permission that does not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceRead> CreateAsync(
        ResourceCreate resource,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Resources.Create).WithBody(resource, ResourceCreate.WriteJson),
            ResourceRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads a resource.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceRead> GetAsync(
        string resource,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Resources.Get, resource),
            ResourceRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Replaces the definition of a resource, or creates the resource if there is none.
    /// </summary>
    /// <remarks>
    /// This deletes the actions that the new definition does not have, with all that
    /// <see cref="ResourceActionsService.DeleteAsync"/> deletes, so users can lose access. The
    /// URN, description, type attributes, attributes, roles and relations stay as they are if the
    /// new definition leaves them out. If it has attributes, roles or relations, they replace all
    /// old ones, as in <see cref="UpdateAsync"/>.
    /// </remarks>
    /// <param name="resource">
    /// The key of the resource, and not its ID. If there is no such resource, the API creates one
    /// with this text as its key.
    /// </param>
    /// <param name="replacement">The new definition.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The resource after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// Another resource has this URN, or the resource is new and its key is taken, as in
    /// <see cref="CreateAsync"/>. Or a published condition set uses an attribute and could not
    /// take its new type.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// The definition names another resource, a role or a permission that does not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceRead> ReplaceAsync(
        string resource,
        ResourceReplace replacement,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Resources.Replace, resource).WithBody(
                replacement,
                ResourceReplace.WriteJson
            ),
            ResourceRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes a resource. Properties that are null in the update stay as they are, and each one
    /// that it has replaces the whole old value.
    /// </summary>
    /// <remarks>
    /// <para>
    /// So new actions, attributes, roles or relations must name all that the resource is to keep.
    /// The API deletes the others with everything that a delete of each one deletes, see
    /// <see cref="ResourceActionsService.DeleteAsync"/>,
    /// <see cref="ResourceAttributesService.DeleteAsync"/>,
    /// <see cref="ResourceRelationsService.DeleteAsync"/> and
    /// <see cref="ResourceRolesService.DeleteAsync"/>. Users can lose access.
    /// </para>
    /// <para>
    /// One that stays keeps the fields that its new definition leaves out. For the
    /// <c>GrantedTo</c> of a role, see <see cref="DerivedRoleBlockEdit"/>. A relation that stays
    /// gets a new description from the API, which replaces your own. It keeps its role derivations
    /// and relationship tuples, even if it now names another resource. To remove them, delete the
    /// relation and create it again.
    /// </para>
    /// </remarks>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The resource after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// Another resource has this URN, or a published condition set uses an attribute and could not
    /// take its new type.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource, or the update names another resource, a role or a permission that
    /// does not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceRead> UpdateAsync(
        string resource,
        ResourceUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Resources.Update, resource).WithBody(update, ResourceUpdate.WriteJson),
            ResourceRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes a resource with everything that belongs to it: its actions, action groups,
    /// attributes, relations, roles with their assignments, resource sets with their rules,
    /// instances with their relationship tuples, and the user invites for its roles and instances.
    /// The API also deletes the relations of other resources to it, and the role derivations that
    /// use them.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string resource,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.Resources.Delete, resource), cancellationToken);
}
