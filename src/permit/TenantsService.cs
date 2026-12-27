using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The tenants of an environment, and the users who belong to them. A tenant is a group of users
/// and resources of your application, such as one of your customers.
/// </summary>
/// <example>
/// <code>
/// try
/// {
///     await permit.Tenants.CreateAsync(new TenantCreate { Key = "acme", Name = "Acme" });
/// }
/// catch (PermitConflictException)
/// {
///     Console.WriteLine("There is already a tenant acme");
/// }
/// await foreach (var user in permit.Tenants.ListAllTenantUsersAsync("acme"))
/// {
///     Console.WriteLine($"{user.Key} is in acme");
/// }
/// </code>
/// </example>
public class TenantsService
{
    private readonly Caller caller;

    internal TenantsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected TenantsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Returns a service for <see cref="CreateAsync"/>, for which the PDP waits until the change
    /// reaches it. Its other methods throw <see cref="InvalidOperationException"/>. This service
    /// does not change.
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
    public virtual TenantsService WithWaitForSync(TimeSpan timeout, SyncPolicy? policy = null) =>
        new(caller.WithWaitForSync(timeout, policy));

    /// <summary>Reads one page of the tenants. The API sorts them by key.</summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<TenantRead>> ListAsync(
        TenantListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Tenants.List),
            options,
            TenantRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all tenants that match, sorted by key. Only a loop over them sends requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The tenants.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<TenantRead> ListAllAsync(
        TenantListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Tenants.List),
            options,
            TenantRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Reads one page of the users who belong to a tenant. Each user comes with this tenant only,
    /// and <see cref="UsersService.GetAsync"/> returns all tenants of a user.
    /// </summary>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The page, which is empty if there is no such tenant. It always has a total count.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// A filter is blank, or the key cannot be one part of a path, such as a blank one, <c>..</c>
    /// or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<UserRead>> ListTenantUsersAsync(
        string tenant,
        TenantUserListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Tenants.ListTenantUsers, tenant),
            options,
            UserRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all users who belong to a tenant and match, each with this tenant only, as in
    /// <see cref="ListTenantUsersAsync"/>. Only a loop over them sends requests.
    /// </summary>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The users, or none if there is no such tenant.</returns>
    /// <exception cref="ArgumentException">
    /// A filter is blank, or the key cannot be one part of a path, such as a blank one, <c>..</c>
    /// or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<UserRead> ListAllTenantUsersAsync(
        string tenant,
        TenantUserListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Tenants.ListTenantUsers, tenant),
            options,
            UserRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Creates a tenant. This call can wait, see <see cref="WithWaitForSync"/>.
    /// </summary>
    /// <param name="tenant">The tenant to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The tenant as the API stored it.</returns>
    /// <exception cref="PermitConflictException">
    /// There is already a tenant with this key.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<TenantRead> CreateAsync(
        TenantCreate tenant,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Tenants.Create).WithBody(tenant, TenantCreate.WriteJson),
            TenantRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads a tenant.</summary>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The tenant.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such tenant.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<TenantRead> GetAsync(
        string tenant,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Tenants.Get, tenant),
            TenantRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes a tenant. Properties that are null in the update stay as they are, and new
    /// attributes replace all old ones.
    /// </summary>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The tenant after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such tenant.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<TenantRead> UpdateAsync(
        string tenant,
        TenantUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Tenants.Update, tenant).WithBody(update, TenantUpdate.WriteJson),
            TenantRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes a tenant with everything that belongs to it, such as its resource instances and the
    /// role assignments in it.
    /// </summary>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such tenant, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(string tenant, CancellationToken cancellationToken = default) =>
        caller.SendAsync(new Call(Routes.Tenants.Delete, tenant), cancellationToken);

    /// <summary>
    /// Creates a user who belongs to a tenant. To add a user who exists already, assign a role in
    /// the tenant with <see cref="UsersService.AssignRoleAsync"/>.
    /// </summary>
    /// <remarks>
    /// The user does not get a role by this. Each role assignment of the new user counts in the
    /// tenant that it names, and the user then belongs to that tenant too.
    /// </remarks>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="user">The user to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The user as the API stored it.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The environment already has a user with this key, or a role assignment names a resource
    /// instance that is in another tenant.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such tenant, or a role assignment names a role, a tenant or a resource that does
    /// not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<UserRead> AddUserAsync(
        string tenant,
        UserCreate user,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Tenants.AddUser, tenant).WithBody(user, UserCreate.WriteJson),
            UserRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Removes a user from a tenant, with the roles that the user has in it and on its resource
    /// instances. If this was the last tenant of the user, the API deletes the user.
    /// </summary>
    /// <remarks>
    /// To take a role away and keep the user, use <see cref="UsersService.UnassignRoleAsync"/>.
    /// </remarks>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="user">The key or ID of the user.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// The tenant has no such user, unless an earlier attempt of this call may have removed the
    /// user.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task RemoveUserAsync(
        string tenant,
        string user,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.Tenants.RemoveUser, tenant, user), cancellationToken);

    /// <summary>
    /// Creates tenants, as <see cref="CreateAsync"/> does. If the call fails with an error of the
    /// API, for example because one tenant exists already, it creates none of them.
    /// </summary>
    /// <param name="tenants">The tenants, at least one.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">There is no tenant.</exception>
    /// <exception cref="PermitConflictException">
    /// There is already a tenant with one of the keys.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// There are more tenants than the API allows in one call, or the API key may not create
    /// tenants.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task BulkCreateAsync(
        IReadOnlyList<TenantCreate> tenants,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Tenants.BulkCreate).WithItems(
                tenants,
                ListBodies.TenantCreateBulkOperation
            ),
            cancellationToken
        );

    /// <summary>
    /// Deletes tenants with everything that belongs to them, as <see cref="DeleteAsync"/> does. If
    /// one of them does not exist, the API deletes none.
    /// </summary>
    /// <param name="tenants">
    /// The keys or IDs of the tenants, at least one, each tenant once.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">There is no tenant.</exception>
    /// <exception cref="PermitForbiddenException">
    /// There are more tenants than the API allows in one call, or the API key may not delete
    /// tenants.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// One of the tenants does not exist or is in the list twice. If the reply to a first attempt
    /// was lost, that attempt can also have deleted them all.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task BulkDeleteAsync(
        IReadOnlyList<string> tenants,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Tenants.BulkDelete).WithItems(
                tenants,
                ListBodies.TenantDeleteBulkOperation
            ),
            cancellationToken
        );
}
