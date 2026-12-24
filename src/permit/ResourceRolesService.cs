using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The roles of a resource, and their derivations. A user has such a role on one instance of the
/// resource, such as <c>editor</c> on one document.
/// </summary>
/// <remarks>
/// A role derivation gives a role to users who have another role on a related resource. For
/// example, the owner of a folder is an editor of each document in it.
/// </remarks>
/// <example>
/// <code>
/// await permit.ResourceRoles.CreateAsync(
///     "document",
///     new ResourceRoleCreate
///     {
///         Key = "editor",
///         Name = "Editor",
///         Permissions = ["read", "write"],
///     }
/// );
///
/// // The owner of a folder is an editor of each document in it.
/// await permit.ResourceRoles.CreateRoleDerivationAsync(
///     "document",
///     "editor",
///     new DerivedRoleRuleCreate
///     {
///         Role = "owner",
///         OnResource = "folder",
///         LinkedByRelation = "parent",
///     }
/// );
/// </code>
/// </example>
public class ResourceRolesService
{
    private readonly Caller caller;

    internal ResourceRolesService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ResourceRolesService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the roles of a resource.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page, which is empty if there is no such resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ResourceRoleRead>> ListAsync(
        string resource,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ResourceRoles.List, resource),
            options,
            ResourceRoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all roles of a resource. Only a loop over them sends requests.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The roles. There are none if there is no such resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ResourceRoleRead> ListAllAsync(
        string resource,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ResourceRoles.List, resource),
            options,
            ResourceRoleRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates a role of a resource.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="role">The role to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The role as the API stored it.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The resource already has a role with this key.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource, or the role names a permission or a role that the resource does
    /// not have.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceRoleRead> CreateAsync(
        string resource,
        ResourceRoleCreate role,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRoles.Create, resource).WithBody(
                role,
                ResourceRoleCreate.WriteJson
            ),
            ResourceRoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads a role of a resource.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The role.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource or role.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceRoleRead> GetAsync(
        string resource,
        string role,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRoles.Get, resource, role),
            ResourceRoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes a role of a resource. Properties that are null in the update stay as they are, and
    /// each one that it has replaces the whole old value, except for <c>GrantedTo</c>, see
    /// <see cref="DerivedRoleBlockEdit"/>. To add or remove single permissions, use
    /// <see cref="AssignPermissionsAsync"/> and <see cref="RemovePermissionsAsync"/>.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The role after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or role, or the update names a permission or a role that the
    /// resource does not have.
    /// </exception>
    /// <exception cref="PermitApiException">
    /// The status is 406 if the role would extend itself, also through other roles.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceRoleRead> UpdateAsync(
        string resource,
        string role,
        ResourceRoleUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRoles.Update, resource, role).WithBody(
                update,
                ResourceRoleUpdate.WriteJson
            ),
            ResourceRoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes a role of a resource with everything that belongs to it: its permissions, its
    /// assignments to users, the user invites for it and its derivations. The API also deletes the
    /// derivations that give other roles to users who have this one. The roles that extend it stay,
    /// without the permissions that they had from it.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or role, unless an earlier attempt of this call may have deleted
    /// the role.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string resource,
        string role,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.ResourceRoles.Delete, resource, role), cancellationToken);

    /// <summary>
    /// Reads the roles that a role extends, those that they extend, and so on. The API gives all of
    /// them in one reply.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The roles, in the order of the API.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource or role.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<ResourceRoleRead>> GetAncestorsAsync(
        string resource,
        string role,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRoles.GetAncestors, resource, role),
            JsonInput.ListIn("roles", ResourceRoleRead.ReadJson),
            cancellationToken
        );

    /// <summary>
    /// Reads the roles that extend a role, those that extend them, and so on. The API gives all of
    /// them in one reply.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The roles, in the order of the API.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource or role.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<ResourceRoleRead>> GetDescendantsAsync(
        string resource,
        string role,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRoles.GetDescendants, resource, role),
            JsonInput.ListIn("roles", ResourceRoleRead.ReadJson),
            cancellationToken
        );

    /// <summary>
    /// Adds permissions to a role of a resource, which keeps those that it has.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="permissions">
    /// The permissions. Each is only the key of an action or an action group of the resource, such
    /// as <c>read</c> and not <c>document:read</c>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The role after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource, role, action or action group.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceRoleRead> AssignPermissionsAsync(
        string resource,
        string role,
        IReadOnlyList<string> permissions,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRoles.AssignPermissions, resource, role).WithBody(
                permissions,
                ListBodies.AddRolePermissions
            ),
            ResourceRoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Removes permissions from a role of a resource. The API skips those that the role does not
    /// have, without an error, and so it does with one that is given with its resource.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="permissions">
    /// The permissions. Each is only the key of an action or an action group of the resource, such
    /// as <c>read</c> and not <c>document:read</c>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The role after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource or role.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceRoleRead> RemovePermissionsAsync(
        string resource,
        string role,
        IReadOnlyList<string> permissions,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRoles.RemovePermissions, resource, role).WithBody(
                permissions,
                ListBodies.RemoveRolePermissions
            ),
            ResourceRoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Creates a role derivation, which gives a role to users who have another role on a related
    /// resource.
    /// </summary>
    /// <remarks>
    /// For a rule with settings, use <see cref="UpdateAsync"/> and not this call. Its
    /// <c>GrantedTo</c> needs all rules that the role is to have, with the settings of the new one.
    /// </remarks>
    /// <param name="resource">The key or ID of the resource of the role that users get.</param>
    /// <param name="role">The key or ID of the role that users get.</param>
    /// <param name="rule">
    /// The role that users must have, its resource, and the relation between the two resources.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The rule.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The role already has this derivation.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource, role or relation.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<DerivedRoleRuleRead> CreateRoleDerivationAsync(
        string resource,
        string role,
        DerivedRoleRuleCreate rule,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRoles.CreateRoleDerivation, resource, role).WithBody(
                rule,
                DerivedRoleRuleCreate.WriteJson
            ),
            DerivedRoleRuleRead.ReadJson,
            cancellationToken
        );

    /// <summary>Deletes a role derivation. Users lose the role that they had from it.</summary>
    /// <param name="resource">The key or ID of the resource of the role that users get.</param>
    /// <param name="role">The key or ID of the role that users get.</param>
    /// <param name="rule">
    /// The role that users must have, its resource, and the relation between the two resources.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource, role or derivation. If the reply to a first attempt was lost,
    /// that attempt can also have deleted the derivation.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteRoleDerivationAsync(
        string resource,
        string role,
        DerivedRoleRuleDelete rule,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRoles.DeleteRoleDerivation, resource, role).WithBody(
                rule,
                DerivedRoleRuleDelete.WriteJson
            ),
            cancellationToken
        );

    /// <summary>
    /// Replaces the conditions for all derivations of a role, including those that it gets later.
    /// </summary>
    /// <param name="resource">The key or ID of the resource of the role that users get.</param>
    /// <param name="role">The key or ID of the role that users get.</param>
    /// <param name="conditions">The new conditions.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The conditions after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource or role.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RoleDerivationSettings> UpdateRoleDerivationConditionsAsync(
        string resource,
        string role,
        RoleDerivationSettings conditions,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceRoles.UpdateRoleDerivationConditions, resource, role).WithBody(
                conditions,
                RoleDerivationSettings.WriteJson
            ),
            RoleDerivationSettings.ReadJson,
            cancellationToken
        );
}
