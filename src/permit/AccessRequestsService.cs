using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The requests of users for access. The client uses its API key, and each method acts as the user
/// that it takes: the one who asks in <see cref="CreateAsync"/> and <see cref="CancelAsync"/>, and
/// the reviewer in <see cref="ApproveAsync"/> and <see cref="DenyAsync"/>.
/// </summary>
/// <remarks>
/// <para>
/// Early access: the API may change, and this service with it, also in a minor release.
/// </para>
/// <para>
/// <see cref="ElementsService"/> has the same methods for the token of a logged-in user.
/// </para>
/// <para>
/// All methods but the lists and <see cref="GetAsync"/> need an API key with write or admin access
/// to the environment.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var asked = await permit.AccessRequests.CreateAsync(
///     "document-access",
///     "anna",
///     "acme",
///     new AccessRequestUserCreate
///     {
///         Details = new AccessRequestCreateDetails { Tenant = "acme", Role = "editor" },
///         Reason = "I write the next report",
///     }
/// );
/// var comment = new AccessRequestReview { ReviewerComment = "Welcome" };
/// var reviewed = await permit.AccessRequests.ApproveAsync(
///     "document-access",
///     "dana",
///     "acme",
///     asked.Id,
///     comment
/// );
/// Console.WriteLine($"The request is {reviewed.Status.Value}");
/// </code>
/// </example>
public class AccessRequestsService
{
    private readonly Caller caller;

    internal AccessRequestsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected AccessRequestsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the access requests that a user can see.</summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// A user with level 1 or 2 in the configuration sees the requests of other users too. A user
    /// with level 3 sees only their own. The API refuses all other users, also for their own
    /// requests. The list has only the requests that were made through this configuration.
    /// </para>
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="user">The key or ID of the user that the call acts as.</param>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">
    /// A filter is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The API key is not valid, there is no such user or tenant, or the user is not in the tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user does not have level 1, 2 or 3 in the configuration.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration, or no such object for a filter.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<AccessRequestListItem>> ListAsync(
        string config,
        string user,
        string tenant,
        AccessRequestListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.AccessRequests.List, config, user, tenant),
            options,
            AccessRequestListItem.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all access requests that match and that a user can see, as <see cref="ListAsync"/>
    /// does. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="user">The key or ID of the user that the call acts as.</param>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The access requests.</returns>
    /// <exception cref="ArgumentException">
    /// A filter is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The API key is not valid, there is no such user or tenant, or the user is not in the tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user does not have level 1, 2 or 3 in the configuration.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration, or no such object for a filter.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<AccessRequestListItem> ListAllAsync(
        string config,
        string user,
        string tenant,
        AccessRequestListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.AccessRequests.List, config, user, tenant),
            options,
            AccessRequestListItem.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Reads an access request. The API refuses this for a user who may not review it, also for the
    /// one who made it. <see cref="ListAsync"/> returns the requests of that user if they have
    /// level 1, 2 or 3 in the configuration.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="user">The key or ID of the user that the call acts as.</param>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="request">The ID of the access request.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The API key is not valid, there is no such user or tenant, or the user is not in the tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">The user may not review the request.</exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or request.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> GetAsync(
        string config,
        string user,
        string tenant,
        string request,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.AccessRequests.Get, config, user, tenant, request),
            AccessRequestRead.ReadJson,
            cancellationToken
        );

    /// <summary>Creates an access request for a user.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="user">The key or ID of the user who asks.</param>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="request">What the user asks for.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The API key is not valid, there is no such user or tenant, or the user is not in the tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key has no write access, or the details name another tenant than the call.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration, or no such role, resource or resource instance.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The user already has an open request with the same details. After its review, the user can
    /// ask again.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> CreateAsync(
        string config,
        string user,
        string tenant,
        AccessRequestUserCreate request,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.AccessRequests.Create, config, user, tenant).WithBody(
                request,
                AccessRequestUserCreate.WriteJson
            ),
            AccessRequestRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Approves an access request. The user who made it gets the role that they asked for, in the
    /// tenant or on the resource instance of the request.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// To give another role, first change the request with
    /// <see cref="ElementsService.UpdateAccessRequestReviewerAsync"/>. A review without a comment
    /// removes the comment of that change.
    /// </para>
    /// <para>
    /// This does not call the webhook of the configuration.
    /// <see cref="ElementsService.ApproveAccessRequestAsync"/> calls it.
    /// </para>
    /// <para>
    /// A reviewer is a user with level 1 in the configuration, or with level 2 if the role of the
    /// request is not at level 1 itself. The API refuses reviewers of their own request, and a
    /// request that is not pending.
    /// </para>
    /// <para>
    /// After a <see cref="PermitConnectionException"/>, a <see cref="PermitServerException"/> or a
    /// <see cref="PermitUnexpectedResponseException"/>, the API may have done it. The client does
    /// not send it again, so read the status first.
    /// </para>
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="user">The key or ID of the reviewer.</param>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="request">The ID of the access request.</param>
    /// <param name="review">What the reviewer says, without a role.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The review has a role, or a key cannot be one part of a path, such as a blank one, <c>..</c>
    /// or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The API key is not valid, there is no such user or tenant, or the user is not in the tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user may not do this, or the request is not pending.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or request.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> ApproveAsync(
        string config,
        string user,
        string tenant,
        string request,
        AccessRequestReview review,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.AccessRequests.Approve, config, user, tenant, request);
        return caller.SendAsync(
            WithApproval(call, review),
            AccessRequestRead.ReadJson,
            cancellationToken
        );
    }

    /// <summary>
    /// Denies an access request. The users who can approve it can also deny it. A review without a
    /// comment removes the earlier one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// After a <see cref="PermitConnectionException"/>, a <see cref="PermitServerException"/> or a
    /// <see cref="PermitUnexpectedResponseException"/>, the API may have done it. The client does
    /// not send it again, so read the status first.
    /// </para>
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="user">The key or ID of the reviewer.</param>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="request">The ID of the access request.</param>
    /// <param name="review">What the reviewer says.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The API key is not valid, there is no such user or tenant, or the user is not in the tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user may not do this, or the request is not pending.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or request.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> DenyAsync(
        string config,
        string user,
        string tenant,
        string request,
        AccessRequestReviewDeny review,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.AccessRequests.Deny, config, user, tenant, request).WithBody(
                review,
                AccessRequestReviewDeny.WriteJson
            ),
            AccessRequestRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Cancels an access request. Only the user who made it can do this, while it is pending, and
    /// only with level 1 or 2 in the configuration. With level 3, use
    /// <see cref="ElementsService.CancelAccessRequestAsync"/> with their token. The API refuses all
    /// other users in both.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// After a <see cref="PermitConnectionException"/>, a <see cref="PermitServerException"/> or a
    /// <see cref="PermitUnexpectedResponseException"/>, the API may have done it. The client does
    /// not send it again, so read the status first.
    /// </para>
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="user">The key or ID of the user who made the request.</param>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="request">The ID of the access request.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The API key is not valid, there is no such user or tenant, or the user is not in the tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user may not do this, or the request is not pending.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or request.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> CancelAsync(
        string config,
        string user,
        string tenant,
        string request,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.AccessRequests.Cancel, config, user, tenant, request),
            AccessRequestRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes the review of an access request. The API has refused this call for every user so
    /// far, so expect a <see cref="PermitForbiddenException"/> and use
    /// <see cref="ElementsService.UpdateAccessRequestReviewerAsync"/>.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="user">The key or ID of the reviewer.</param>
    /// <param name="tenant">The key or ID of the tenant.</param>
    /// <param name="request">The ID of the access request.</param>
    /// <param name="review">What the reviewer says, and the new role if it changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The API key is not valid, there is no such user or tenant, or the user is not in the tenant.
    /// </exception>
    /// <exception cref="PermitForbiddenException">The API refuses the call.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> UpdateReviewerAsync(
        string config,
        string user,
        string tenant,
        string request,
        AccessRequestReview review,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.AccessRequests.UpdateReviewer, config, user, tenant, request).WithBody(
                review,
                AccessRequestReview.WriteJson
            ),
            AccessRequestRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Adds the review of an approval to a call. An approval gives the role of the request, so this
    /// refuses a role in the review.
    /// </summary>
    /// <exception cref="ArgumentException">The review has a role.</exception>
    internal static Call WithApproval(Call call, AccessRequestReview review)
    {
        ArgumentNullException.ThrowIfNull(review);
        return review.Role is null
            ? call.WithBody(review, AccessRequestReview.WriteJson)
            : throw new ArgumentException(
                "The review has a role, but an approval gives the role of the request. Change that"
                    + " first with permit.Elements.UpdateAccessRequestReviewerAsync.",
                nameof(review)
            );
    }
}
