using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The invites of people who are not yet users of a tenant. Each invite names a tenant and the role
/// that the person gets there, or on one of its resource instances, after the approval.
/// </summary>
/// <example>
/// <code>
/// // An invite takes the IDs of the role and the tenant, and not their keys.
/// var viewer = await permit.Roles.GetAsync("viewer");
/// var acme = await permit.Tenants.GetAsync("acme");
/// var invite = await permit.UserInvites.CreateAsync(
///     new UserInviteCreate
///     {
///         Email = "carol@example.com",
///         Key = "carol",
///         FirstName = null,
///         LastName = null,
///         RoleId = viewer.Id,
///         TenantId = acme.Id,
///         ResourceInstanceId = null,
///         Status = UserInviteStatus.Pending,
///     }
/// );
///
/// // When carol accepts:
/// var approval = new UserInviteApprove
/// {
///     Email = invite.Email,
///     Key = "carol",
///     Attributes = null,
/// };
/// await permit.UserInvites.ApproveAsync(invite.Id, approval);
/// </code>
/// </example>
public class UserInvitesService
{
    private readonly Caller caller;

    internal UserInvitesService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected UserInvitesService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the invites.</summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page. It always has a total count.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitNotFoundException">
    /// A filter names a role or a tenant that does not exist.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<UserInviteRead>> ListAsync(
        UserInviteListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.UserInvites.List),
            options,
            UserInviteRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all invites that match. Only a loop over them sends requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The invites.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitNotFoundException">
    /// A filter names a role or a tenant that does not exist.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<UserInviteRead> ListAllAsync(
        UserInviteListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.UserInvites.List),
            options,
            UserInviteRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates an invite. This stores it and sends no email.</summary>
    /// <param name="invite">The invite to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The invite as the API stored it.</returns>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<UserInviteRead> CreateAsync(
        UserInviteCreate invite,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.UserInvites.Create).WithBody(invite, UserInviteCreate.WriteJson),
            UserInviteRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads an invite.</summary>
    /// <param name="invite">The ID of the invite.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The invite.</returns>
    /// <exception cref="ArgumentException">
    /// The ID cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such invite.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<UserInviteRead> GetAsync(
        string invite,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.UserInvites.Get, invite),
            UserInviteRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Replaces the values of an invite. A property that is null in the update removes its value.
    /// </summary>
    /// <remarks>
    /// The status <see cref="UserInviteStatus.Approved"/> is only stored by this, and creates no
    /// user. To approve an invite, use <see cref="ApproveAsync"/>.
    /// </remarks>
    /// <param name="invite">The ID of the invite.</param>
    /// <param name="update">All values of the invite.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The invite after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The ID cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such invite.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<UserInviteRead> UpdateAsync(
        string invite,
        UserInviteUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.UserInvites.Update, invite).WithBody(
                update,
                UserInviteUpdate.WriteJson
            ),
            UserInviteRead.ReadJson,
            cancellationToken
        );

    /// <summary>Deletes an invite. A user whom its approval created stays.</summary>
    /// <param name="invite">The ID of the invite.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The ID cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such invite, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(string invite, CancellationToken cancellationToken = default) =>
        caller.SendAsync(new Call(Routes.UserInvites.Delete, invite), cancellationToken);

    /// <summary>
    /// Approves an invite. This creates the user, or takes the one who already has the key, adds
    /// the user to the tenant of the invite and assigns the role of the invite.
    /// </summary>
    /// <remarks>
    /// A new user gets the email and the names of the invite, and the attributes of the approval.
    /// An existing user with another email gets the email of the invite, and the attributes of the
    /// approval, if there are any, replace all old ones. An existing user with the same email stays
    /// as it is, and the attributes of the approval are not stored.
    /// </remarks>
    /// <param name="invite">The ID of the invite.</param>
    /// <param name="approval">
    /// The key of the user, and the email of the invite. The API takes an ID for the key of a new
    /// user, also the ID of a user who exists.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The user, with only the tenant of the invite and without the role that this call assigned.
    /// <see cref="UsersService.GetAsync"/> then returns all tenants of the user, with the roles in
    /// them.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The ID cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such invite.</exception>
    /// <exception cref="PermitApiException">
    /// The status is 400 if the invite is approved already, has another email, or names a resource
    /// instance that is not in its tenant or a role of another resource.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<UserRead> ApproveAsync(
        string invite,
        UserInviteApprove approval,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.UserInvites.Approve, invite).WithBody(
                approval,
                UserInviteApprove.WriteJson
            ),
            UserRead.ReadJson,
            cancellationToken
        );
}
