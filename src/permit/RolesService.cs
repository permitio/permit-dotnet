using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The tenant roles of an environment. A user has such a role in a tenant, and it can give
/// permissions on every resource. For the roles of one resource, see
/// <see cref="ResourceRolesService"/>.
/// </summary>
/// <example>
/// <code>
/// await permit.Roles.CreateAsync(
///     new RoleCreate
///     {
///         Key = "editor",
///         Name = "Editor",
///         Permissions = ["document:read"],
///     }
/// );
/// var editor = await permit.Roles.AssignPermissionsAsync("editor", ["document:write"]);
/// Console.WriteLine($"{editor.Key} has {editor.Permissions?.Count} permissions");
/// </code>
/// </example>
public class RolesService
{
    private readonly Caller caller;

    internal RolesService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected RolesService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the roles.</summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<RoleRead>> ListAsync(
        RoleListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Roles.List),
            options,
            RoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>Returns all roles that match. Only a loop over them sends requests.</summary>
    /// <remarks>
    /// The API sorts them by the time of creation, which is the same for all roles that one
    /// <see cref="BulkReplaceAsync"/> or one copy of an environment created. If these fill more
    /// than one page, a loop can miss a role or give it twice, also when nothing changes. Before
    /// you act on a role that is missing, ask for it with <see cref="GetAsync"/>.
    /// </remarks>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The roles.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<RoleRead> ListAllAsync(
        RoleListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Roles.List),
            options,
            RoleRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates a role.</summary>
    /// <param name="role">The role to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The role as the API stored it.</returns>
    /// <exception cref="PermitConflictException">
    /// There is already a tenant role, a user set or a resource with this key, or
    /// <see cref="BulkReplaceAsync"/> has used it for a role of a resource.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// The role names a permission or a role that does not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RoleRead> CreateAsync(
        RoleCreate role,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Roles.Create).WithBody(role, RoleCreate.WriteJson),
            RoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads a role.</summary>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The role.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such role.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RoleRead> GetAsync(
        string role,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.Roles.Get, role), RoleRead.ReadJson, cancellationToken);

    /// <summary>
    /// Changes a role. Properties that are null in the update stay as they are, and each one that
    /// it has replaces the whole old value, except for <c>GrantedTo</c>, see
    /// <see cref="DerivedRoleBlockEdit"/>. To add or remove single permissions, use
    /// <see cref="AssignPermissionsAsync"/> and <see cref="RemovePermissionsAsync"/>.
    /// </summary>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The role after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such role, or the update names a permission or a role that does not exist.
    /// </exception>
    /// <exception cref="PermitApiException">
    /// The status is 406 if the role would extend itself, also through other roles.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RoleRead> UpdateAsync(
        string role,
        RoleUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Roles.Update, role).WithBody(update, RoleUpdate.WriteJson),
            RoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes a role with everything that belongs to it: its permissions, its assignments to
    /// users, the user invites for it, its condition set rules and its derivations. The API also
    /// deletes the derivations that give other roles to users who have this one. The roles that
    /// extend it stay, without the permissions that they had from it.
    /// </summary>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such role, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(string role, CancellationToken cancellationToken = default) =>
        caller.SendAsync(new Call(Routes.Roles.Delete, role), cancellationToken);

    /// <summary>
    /// Reads the roles that a role extends, those that they extend, and so on. The API gives all of
    /// them in one reply.
    /// </summary>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The roles, in the order of the API.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such role.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<RoleRead>> GetAncestorsAsync(
        string role,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Roles.GetAncestors, role),
            JsonInput.ListIn("roles", RoleRead.ReadJson),
            cancellationToken
        );

    /// <summary>
    /// Reads the roles that extend a role, those that extend them, and so on. The API gives all of
    /// them in one reply.
    /// </summary>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The roles, in the order of the API.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such role.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<RoleRead>> GetDescendantsAsync(
        string role,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Roles.GetDescendants, role),
            JsonInput.ListIn("roles", RoleRead.ReadJson),
            cancellationToken
        );

    /// <summary>Adds permissions to a role, which keeps those that it has.</summary>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="permissions">
    /// The permissions. Each is an action or an action group with its resource, such as
    /// <c>document:read</c>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The role after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such role or permission.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RoleRead> AssignPermissionsAsync(
        string role,
        IReadOnlyList<string> permissions,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Roles.AssignPermissions, role).WithBody(
                permissions,
                ListBodies.AddRolePermissions
            ),
            RoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Removes permissions from a role. The API skips those that the role does not have, without an
    /// error.
    /// </summary>
    /// <param name="role">The key or ID of the role.</param>
    /// <param name="permissions">
    /// The permissions. Each is an action or an action group with its resource, such as
    /// <c>document:read</c>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The role after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such role.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RoleRead> RemovePermissionsAsync(
        string role,
        IReadOnlyList<string> permissions,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Roles.RemovePermissions, role).WithBody(
                permissions,
                ListBodies.RemoveRolePermissions
            ),
            RoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Creates each role that does not exist, and replaces each one that does. The list can have
    /// tenant roles and roles of resources. Other roles stay as they are. If the API answers with
    /// an error, it changed nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is not an <see cref="UpdateAsync"/>. A role that exists loses its description, its
    /// attributes and its permissions for single actions if the new definition leaves them out. It
    /// keeps the roles that it extends, its derivations and its action groups. To change the
    /// settings of a derivation that the role already has, use an update of the role and not this
    /// call.
    /// </para>
    /// <para>
    /// The key of a role of a resource in the list is then also taken for <see cref="CreateAsync"/>
    /// and <see cref="ResourcesService.CreateAsync"/>, even after that role is deleted.
    /// </para>
    /// <para>
    /// The client sends the request again after a server error or a lost reply. The roles that an
    /// earlier attempt created are then in <see cref="RoleCreateBulkOperationResult.Updated"/>.
    /// </para>
    /// </remarks>
    /// <param name="roles">The roles, at least one, and each of them once.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The keys of the roles that the call created and of those that it replaced, in no particular
    /// order. The key of a role of a resource has the form <c>document#editor</c>.
    /// </returns>
    /// <exception cref="ArgumentException">The list is empty.</exception>
    /// <exception cref="PermitForbiddenException">
    /// There are more roles than the API allows in one call, or the API key may not change roles.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// A role names a resource, an action or a role that does not exist.
    /// </exception>
    /// <exception cref="PermitApiException">
    /// The status is 406 if a role would extend itself, also through other roles.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RoleCreateBulkOperationResult> BulkReplaceAsync(
        IReadOnlyList<RoleCreateBulk> roles,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Roles.BulkReplace).WithItems(roles, ListBodies.RoleCreateBulkOperation),
            RoleCreateBulkOperationResult.ReadJson,
            cancellationToken
        );
}
