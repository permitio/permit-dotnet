using System.Net;
using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The users of an environment, and the roles that they have. To list or change the roles of
/// several users, see <see cref="RoleAssignmentsService"/>.
/// </summary>
/// <example>
/// <code>
/// var anna = new UserCreate { Key = "anna", Email = "anna@example.com" };
/// var saved = await permit.Users.SyncAsync(anna);
/// Console.WriteLine(saved.Created ? "Created anna" : "Updated anna");
///
/// var editor = new UserRoleCreate { Role = "editor", Tenant = "acme" };
/// await permit.Users.AssignRoleAsync("anna", editor);
/// </code>
/// </example>
public class UsersService
{
    private readonly Caller caller;

    internal UsersService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected UsersService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Returns a service for <see cref="CreateAsync"/>, <see cref="UpdateAsync"/>,
    /// <see cref="SyncAsync"/>, <see cref="AssignRoleAsync"/> and <see cref="UnassignRoleAsync"/>,
    /// for which the PDP waits until the change reaches it. Its other methods throw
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
    public virtual UsersService WithWaitForSync(TimeSpan timeout, SyncPolicy? policy = null) =>
        new(caller.WithWaitForSync(timeout, policy));

    /// <summary>Reads one page of the users.</summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page. It always has a total count.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<UserRead>> ListAsync(
        UserListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Users.List),
            options,
            UserRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all users that match. Only a loop over them sends requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The users.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<UserRead> ListAllAsync(
        UserListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Users.List),
            options,
            UserRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Reads a user.</summary>
    /// <param name="user">The key or ID of the user.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The user.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such user.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<UserRead> GetAsync(
        string user,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.Users.Get, user), UserRead.ReadJson, cancellationToken);

    /// <summary>
    /// Creates a user, with the role assignments that it has. This call can wait, see
    /// <see cref="WithWaitForSync"/>. The wait is for the user, and a role can reach the PDP later.
    /// To wait for a role, use <see cref="AssignRoleAsync"/>.
    /// </summary>
    /// <param name="user">The user to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The user as the API stored it. If the call assigns roles, the roles and the tenants here,
    /// with their status, can be incomplete or wrong. Read the user again with
    /// <see cref="GetAsync"/> to see them. For roles on resource instances, use
    /// <see cref="ListAllAssignedRolesAsync"/>.
    /// </returns>
    /// <exception cref="PermitConflictException">
    /// There is already a user with this key, or a role assignment names a resource instance that
    /// is in another tenant.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// A role assignment names a role, a tenant or a resource that does not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<UserRead> CreateAsync(
        UserCreate user,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Users.Create).WithBody(user, UserCreate.WriteJson),
            UserRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes a user. Properties that are null in the update stay as they are, and new attributes
    /// replace all old ones. This call can wait, see <see cref="WithWaitForSync"/>.
    /// </summary>
    /// <param name="user">The key or ID of the user.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The user after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such user.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<UserRead> UpdateAsync(
        string user,
        UserUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Users.Update, user).WithBody(update, UserUpdate.WriteJson),
            UserRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Creates a user, or updates the one with the same key. Use this when a user logs in, for
    /// example. This call can wait, see <see cref="WithWaitForSync"/>. The wait is for the user,
    /// and a role can reach the PDP later. To wait for a role, use <see cref="AssignRoleAsync"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Properties of an existing user that are null here stay as they are, and new attributes
    /// replace all old ones. The role assignments are added to those that the user has. This never
    /// removes a role, see <see cref="UnassignRoleAsync"/>.
    /// </para>
    /// <para>
    /// The API also takes the ID of a user here.
    /// </para>
    /// <para>
    /// Permit uses the names <c>roles</c> and <c>tenants</c> itself. Do not use them for attributes
    /// of a user, and pass on only those claims of a login that your rules need.
    /// </para>
    /// </remarks>
    /// <param name="user">The user to create or update.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The user after the change, and whether it is new. If the call assigns roles, the roles and
    /// the tenants here, with their status, can be incomplete or wrong. Read the user again with
    /// <see cref="GetAsync"/> to see them. For roles on resource instances, use
    /// <see cref="ListAllAssignedRolesAsync"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// A role assignment names a resource instance that is in another tenant.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// A role assignment names a role, a tenant or a resource that does not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual async Task<UserSyncResult> SyncAsync(
        UserCreate user,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(user);
        var call = new Call(Routes.Users.Sync, user.Key).WithBody(user, UserCreate.WriteJson);
        var reply = await caller.SendAsync(call, cancellationToken).ConfigureAwait(false);
        return new UserSyncResult
        {
            User = reply.Read(UserRead.ReadJson),
            Created = reply.StatusCode == (int)HttpStatusCode.Created,
        };
    }

    /// <summary>
    /// Deletes a user with everything that belongs to it, such as its role assignments.
    /// </summary>
    /// <param name="user">The key or ID of the user.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such user, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(string user, CancellationToken cancellationToken = default) =>
        caller.SendAsync(new Call(Routes.Users.Delete, user), cancellationToken);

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
    /// <param name="user">The key or ID of the user.</param>
    /// <param name="role">The role, and where the user gets it.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The assignment as the API stored it.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The resource instance is in another tenant, or another call for the same assignment runs at
    /// the same moment.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such user, role, tenant or resource instance.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<RoleAssignmentRead> AssignRoleAsync(
        string user,
        UserRoleCreate role,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.Users.AssignRole, user).WithBody(role, UserRoleCreate.WriteJson);
        return caller.SendAsync(
            RoleAssignmentsService.Assigning(call, role.Role),
            RoleAssignmentRead.ReadJson,
            cancellationToken
        );
    }

    /// <summary>
    /// Removes a role from a user. If this was the last role of the user in the tenant and on its
    /// resource instances, the user no longer belongs to the tenant. This call can wait, see
    /// <see cref="WithWaitForSync"/>.
    /// </summary>
    /// <param name="user">The key or ID of the user.</param>
    /// <param name="role">The role, and where the user has it.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// The user does not have this role there. If the reply to a first attempt was lost, that
    /// attempt can also have removed it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task UnassignRoleAsync(
        string user,
        UserRoleRemove role,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Users.UnassignRole, user).WithBody(role, UserRoleRemove.WriteJson),
            cancellationToken
        );

    /// <summary>
    /// Returns the role assignments of a user, with those on resource instances. Only a loop over
    /// them sends requests.
    /// </summary>
    /// <param name="user">The key or ID of the user.</param>
    /// <param name="tenant">
    /// The key or ID of a tenant, to return only the assignments in it. If it is null, those of all
    /// tenants are returned.
    /// </param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The assignments, none if there is no such user or tenant.</returns>
    /// <exception cref="ArgumentException">The user or the tenant is blank.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<RoleAssignmentRead> ListAllAssignedRolesAsync(
        string user,
        string? tenant = null,
        CancellationToken cancellationToken = default
    )
    {
        // Without its filter, the list would have the roles of every user.
        ArgumentException.ThrowIfNullOrWhiteSpace(user);
        var route = Routes.RoleAssignments.List with
        {
            Operation = $"Users.{nameof(ListAllAssignedRolesAsync)}",
        };
        return caller.ListAllAsync(
            new Call(route),
            new RoleAssignmentListOptions
            {
                Users = [user],
                Tenants = tenant is null ? null : [tenant],
            },
            RoleAssignmentRead.ReadJson,
            cancellationToken: cancellationToken
        );
    }

    /// <summary>
    /// Creates users, as <see cref="CreateAsync"/> does. If the call fails with an error of the
    /// API, for example because one user exists already, it creates none of them.
    /// </summary>
    /// <param name="users">The users, at least one.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">There is no user.</exception>
    /// <exception cref="PermitConflictException">
    /// There is already a user with one of the keys, or a role assignment names a resource instance
    /// that is in another tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// There are more users than the API allows in one call, or the API key may not create users.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// A role assignment names a role, a tenant or a resource that does not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task BulkCreateAsync(
        IReadOnlyList<UserCreate> users,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Users.BulkCreate).WithItems(users, ListBodies.UserCreateBulkOperation),
            cancellationToken
        );

    /// <summary>
    /// Creates each user that does not exist, and updates each one that does, as
    /// <see cref="SyncAsync"/> does. If the call fails with an error of the API, it changes
    /// nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Properties of an existing user that are null here stay as they are, and no role is removed.
    /// </para>
    /// <para>
    /// Permit uses the names <c>roles</c> and <c>tenants</c> itself. Do not use them for attributes
    /// of a user, and pass on only those claims of a login that your rules need.
    /// </para>
    /// </remarks>
    /// <param name="users">The users, at least one, each key once.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">There is no user.</exception>
    /// <exception cref="PermitConflictException">
    /// A role assignment names a resource instance that is in another tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// There are more users or role assignments than the API allows in one call, or the API key may
    /// not update users.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// A role assignment names a role, a tenant or a resource that does not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task BulkReplaceAsync(
        IReadOnlyList<UserCreate> users,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Users.BulkReplace).WithItems(
                users,
                ListBodies.UserReplaceBulkOperation
            ),
            cancellationToken
        );

    /// <summary>
    /// Deletes users with everything that belongs to them, such as their role assignments. Users
    /// that do not exist are skipped, and the API does not say which or how many those were.
    /// </summary>
    /// <param name="users">The keys or IDs of the users, at least one.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">There is no user.</exception>
    /// <exception cref="PermitForbiddenException">
    /// There are more users than the API allows in one call, or the API key may not delete users.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task BulkDeleteAsync(
        IReadOnlyList<string> users,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Users.BulkDelete).WithItems(users, ListBodies.UserDeleteBulkOperation),
            cancellationToken
        );
}
