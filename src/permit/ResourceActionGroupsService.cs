using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The action groups of a resource. A group names several actions of the resource, so that one
/// permission can stand for all of them.
/// </summary>
/// <example>
/// <code>
/// await permit.ResourceActionGroups.CreateAsync(
///     "document",
///     new ResourceActionGroupCreate
///     {
///         Key = "manage",
///         Name = "Manage",
///         Actions = ["read", "write"],
///     }
/// );
///
/// // One permission gives the role both actions.
/// await permit.Roles.AssignPermissionsAsync("manager", ["document:manage"]);
/// </code>
/// </example>
public class ResourceActionGroupsService
{
    private readonly Caller caller;

    internal ResourceActionGroupsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ResourceActionGroupsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the action groups of a resource.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page, which is empty if there is no such resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash. Or
    /// a filter is blank, or an attribute cannot have the value.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ResourceActionGroupRead>> ListAsync(
        string resource,
        ResourceActionGroupListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ResourceActionGroups.List, resource),
            options,
            ResourceActionGroupRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all action groups of a resource that match. Only a loop over them sends requests.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The action groups, or none if there is no such resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash. Or
    /// a filter is blank, or an attribute cannot have the value.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ResourceActionGroupRead> ListAllAsync(
        string resource,
        ResourceActionGroupListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ResourceActionGroups.List, resource),
            options,
            ResourceActionGroupRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates an action group.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="actionGroup">The action group to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The action group as the API stored it.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The resource already has an action group or an action with this key.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource, or it does not have an action that the group names.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceActionGroupRead> CreateAsync(
        string resource,
        ResourceActionGroupCreate actionGroup,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceActionGroups.Create, resource).WithBody(
                actionGroup,
                ResourceActionGroupCreate.WriteJson
            ),
            ResourceActionGroupRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads an action group.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="actionGroup">The key or ID of the action group.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The action group.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or action group.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceActionGroupRead> GetAsync(
        string resource,
        string actionGroup,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceActionGroups.Get, resource, actionGroup),
            ResourceActionGroupRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes an action group. Properties that are null in the update stay as they are, and each
    /// one that it has replaces the whole old value. So new actions must name all that the group is
    /// to keep, and an empty list removes all of them.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="actionGroup">The key or ID of the action group.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The action group after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource, action group or action.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceActionGroupRead> UpdateAsync(
        string resource,
        string actionGroup,
        ResourceActionGroupUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceActionGroups.Update, resource, actionGroup).WithBody(
                update,
                ResourceActionGroupUpdate.WriteJson
            ),
            ResourceActionGroupRead.ReadJson,
            cancellationToken
        );

    /// <summary>Deletes an action group, with the permissions that name it.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="actionGroup">The key or ID of the action group.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or action group, unless an earlier attempt of this call may have
    /// deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string resource,
        string actionGroup,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceActionGroups.Delete, resource, actionGroup),
            cancellationToken
        );
}
