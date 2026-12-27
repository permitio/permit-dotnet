using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The resource instances of an environment, which are the objects to protect, such as one document
/// in a tenant. A method that acts on one instance takes it with its resource, such as
/// <c>document:report-7</c>, or takes its ID.
/// </summary>
/// <remarks>
/// Attributes keep each integer of up to 64 bits exactly, and the API rounds decimals to 64-bit
/// floating point. The client refuses a number of 2^64 or more. Send it as a text.
/// </remarks>
/// <example>
/// <code>
/// await permit.ResourceInstances.CreateAsync(
///     new ResourceInstanceCreate
///     {
///         Resource = "document",
///         Key = "report-7",
///         Tenant = "acme",
///         Attributes = new Dictionary&lt;string, object?> { ["public"] = false },
///     }
/// );
///
/// var publish = new ResourceInstanceUpdate
/// {
///     Attributes = new Dictionary&lt;string, object?> { ["public"] = true },
/// };
/// await permit.ResourceInstances.UpdateAsync("document:report-7", publish);
/// </code>
/// </example>
public class ResourceInstancesService
{
    private readonly Caller caller;

    internal ResourceInstancesService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ResourceInstancesService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Returns a service for <see cref="CreateAsync"/> and <see cref="UpdateAsync"/>, for which the
    /// PDP waits until the change reaches it. Its other methods throw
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
    public virtual ResourceInstancesService WithWaitForSync(
        TimeSpan timeout,
        SyncPolicy? policy = null
    ) => new(caller.WithWaitForSync(timeout, policy));

    /// <summary>
    /// Reads one page of the resource instances, without their relationships.
    /// </summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page. It has no items if the tenant or the resource does not exist.</returns>
    /// <exception cref="ArgumentException">A filter is blank or has no values.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ResourceInstanceRead>> ListAsync(
        ResourceInstanceListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ResourceInstances.List),
            options,
            ResourceInstanceRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all resource instances that match, without their relationships. Only a loop over
    /// them sends requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The instances.</returns>
    /// <exception cref="ArgumentException">A filter is blank or has no values.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ResourceInstanceRead> ListAllAsync(
        ResourceInstanceListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ResourceInstances.List),
            options,
            ResourceInstanceRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Reads one page of the resource instances, with the relationships in which each is the
    /// subject or the object.
    /// </summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page. It has no items if the tenant or the resource does not exist.</returns>
    /// <exception cref="ArgumentException">A filter is blank or has no values.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ResourceInstanceDetailedRead>> ListDetailedAsync(
        ResourceInstanceListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ResourceInstances.ListDetailed),
            WithoutCount(options),
            ResourceInstanceDetailedRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all resource instances that match, with the relationships in which each is the
    /// subject or the object. Only a loop over them sends requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The instances.</returns>
    /// <exception cref="ArgumentException">A filter is blank or has no values.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ResourceInstanceDetailedRead> ListAllDetailedAsync(
        ResourceInstanceListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ResourceInstances.ListDetailed),
            WithoutCount(options),
            ResourceInstanceDetailedRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Reads a resource instance.</summary>
    /// <param name="instance">The instance, such as <c>document:report-7</c>, or its ID.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The instance.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such instance.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceInstanceRead> GetAsync(
        string instance,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceInstances.Get, instance),
            ResourceInstanceRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Creates a resource instance. This call can wait, see <see cref="WithWaitForSync"/>.
    /// </summary>
    /// <param name="instance">The instance to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The instance as the API stored it.</returns>
    /// <exception cref="PermitConflictException">
    /// The resource already has an instance with this key, in this tenant or another.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource or tenant.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceInstanceRead> CreateAsync(
        ResourceInstanceCreate instance,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceInstances.Create).WithBody(
                instance,
                ResourceInstanceCreate.WriteJson
            ),
            ResourceInstanceRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes the attributes of a resource instance. New attributes replace all old ones. This
    /// call can wait, see <see cref="WithWaitForSync"/>.
    /// </summary>
    /// <param name="instance">The instance, such as <c>document:report-7</c>, or its ID.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The instance after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such instance.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceInstanceRead> UpdateAsync(
        string instance,
        ResourceInstanceUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceInstances.Update, instance).WithBody(
                update,
                ResourceInstanceUpdate.WriteJson
            ),
            ResourceInstanceRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes a resource instance, with its relationship tuples, the assignments of roles on it
    /// and the user invites for it.
    /// </summary>
    /// <param name="instance">The instance, such as <c>document:report-7</c>, or its ID.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such instance, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string instance,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.ResourceInstances.Delete, instance), cancellationToken);

    /// <summary>
    /// Creates each resource instance that does not exist, and replaces the attributes of each one
    /// that does. If the call fails with an error of the API, it changes nothing.
    /// </summary>
    /// <remarks>
    /// An instance that exists loses its attributes if the new definition leaves them out. It stays
    /// in its tenant even if the new definition names another.
    /// </remarks>
    /// <param name="instances">
    /// The instances, at least one, and each of them once. Each has the keys of its resource and
    /// its tenant, because the API does not take IDs here.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">The list is empty.</exception>
    /// <exception cref="PermitForbiddenException">
    /// There are more instances than the API allows in one call, or the API key may not change
    /// instances.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// An instance names a resource or a tenant that does not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task BulkReplaceAsync(
        IReadOnlyList<ResourceInstanceCreate> instances,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceInstances.BulkReplace).WithItems(
                instances,
                ListBodies.ResourceInstanceCreateBulkOperation
            ),
            cancellationToken
        );

    /// <summary>
    /// Deletes resource instances, with their relationship tuples, the assignments of roles on them
    /// and the user invites for them. Instances that do not exist are skipped.
    /// </summary>
    /// <param name="instances">
    /// The instances, at least one, each with its resource, such as <c>document:report-7</c>. The
    /// API does not take IDs here.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">The list is empty.</exception>
    /// <exception cref="PermitForbiddenException">
    /// There are more instances than the API allows in one call, or the API key may not delete
    /// instances.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// An instance names a resource that does not exist. The call then deletes nothing.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task BulkDeleteAsync(
        IReadOnlyList<string> instances,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceInstances.BulkDelete).WithItems(
                instances,
                ListBodies.ResourceInstanceDeleteBulkOperation
            ),
            cancellationToken
        );

    /// <summary>The detailed lists always have a total count, and no parameter for it.</summary>
    private static ResourceInstanceListOptions? WithoutCount(
        ResourceInstanceListOptions? options
    ) => options is null ? null : options with { IncludeTotalCount = false };
}
