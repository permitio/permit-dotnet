using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The actions of a resource, such as <c>read</c>. A role or a condition set permits a user to
/// perform an action on a resource.
/// </summary>
/// <example>
/// <code>
/// var share = new ResourceActionCreate { Key = "share", Name = "Share" };
/// await permit.ResourceActions.CreateAsync("document", share);
/// await permit.Roles.AssignPermissionsAsync("editor", ["document:share"]);
/// </code>
/// </example>
public class ResourceActionsService
{
    private readonly Caller caller;

    internal ResourceActionsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ResourceActionsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the actions of a resource.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page, which is empty if there is no such resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash. Or
    /// a filter is blank, or an attribute cannot have the value.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ResourceActionRead>> ListAsync(
        string resource,
        ResourceActionListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ResourceActions.List, resource),
            options,
            ResourceActionRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all actions of a resource that match. Only a loop over them sends requests.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The actions, or none if there is no such resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash. Or
    /// a filter is blank, or an attribute cannot have the value.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ResourceActionRead> ListAllAsync(
        string resource,
        ResourceActionListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ResourceActions.List, resource),
            options,
            ResourceActionRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates an action.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="action">The action to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The action as the API stored it.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The resource already has an action or an action group with this key.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceActionRead> CreateAsync(
        string resource,
        ResourceActionCreate action,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceActions.Create, resource).WithBody(
                action,
                ResourceActionCreate.WriteJson
            ),
            ResourceActionRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads an action.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="action">The key or ID of the action.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The action.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource or action.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceActionRead> GetAsync(
        string resource,
        string action,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceActions.Get, resource, action),
            ResourceActionRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes an action. Properties that are null in the update stay as they are, and each one
    /// that it has replaces the whole old value.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="action">The key or ID of the action.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The action after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource or action.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceActionRead> UpdateAsync(
        string resource,
        string action,
        ResourceActionUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceActions.Update, resource, action).WithBody(
                update,
                ResourceActionUpdate.WriteJson
            ),
            ResourceActionRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes an action, with the permissions and the condition set rules that allow it. Action
    /// groups lose it too.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="action">The key or ID of the action.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or action, unless an earlier attempt of this call may have deleted
    /// it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string resource,
        string action,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceActions.Delete, resource, action),
            cancellationToken
        );
}
