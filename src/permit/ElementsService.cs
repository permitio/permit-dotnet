using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Permit Elements, the user interfaces that you embed in your application. Your server logs a user
/// in with <see cref="LoginAsUserAsync"/>.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="LoginAsUserAsync"/> uses the API key. The other methods act as the logged-in user:
/// they send the token of that user in place of the API key, and the client does not keep it.
/// <see cref="AccessRequestsService"/> has the methods for access requests with the API key.
/// </para>
/// <para>
/// Early access: the API may change, and these other methods with it, also in a minor release.
/// </para>
/// </remarks>
public class ElementsService
{
    private readonly Caller caller;

    internal ElementsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ElementsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Logs a user in to Permit Elements, in one tenant. A login that the API refuses does not
    /// throw: check <see cref="ElementsLogin.Error"/> before you use the reply.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The environment is that of the API key, and <see cref="Permit.WithScope"/> does not change
    /// it. The key must belong to an environment and have write or admin access.
    /// </para>
    /// <para>
    /// The API refuses a login if there is no such user or tenant, if the user is not in the
    /// tenant, or if the key belongs to a project or an organization. The reply then has no tokens,
    /// and its URL leads to a page with the error.
    /// </para>
    /// <para>
    /// What your server returns to the browser depends on the login method there. For <c>cookie</c>
    /// redirect to the URL. For <c>bearer</c> and <c>header</c> return the JSON
    /// <c>{"url": "..."}</c> with the URL. For <c>supportsPrivateBrowser</c> return the same JSON
    /// with the <see cref="ElementsLogin.ElementsToken"/> as the <c>url</c>.
    /// </para>
    /// <para>
    /// The URL and the tokens log the user in, so do not log them. Each is a <see cref="Secret"/>,
    /// and only <see cref="Secret.Reveal"/> returns its text. Serialized as JSON it is empty.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var login = await permit.Elements.LoginAsUserAsync("anna", "acme");
    /// var reply = login.Error is null
    ///     ? Results.Json(new { url = login.RedirectUrl.Reveal() })
    ///     : Results.Forbid();
    /// </code>
    /// </example>
    /// <param name="user">The key or ID of the user.</param>
    /// <param name="tenant">The key or ID of the tenant that the user will see.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The URL to send the user to and the tokens, or the error.</returns>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ElementsLogin> LoginAsUserAsync(
        string user,
        string tenant,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(tenant);
        return caller.SendAsync(
            new Call(Routes.Elements.LoginAsUser).WithBody((user, tenant), WriteLogin),
            ElementsLogin.ReadJson,
            cancellationToken
        );
    }

    /// <summary>Reads one page of the access requests that the user can see.</summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// A user with level 1 or 2 in the configuration sees the requests of other users too. A user
    /// with level 3 sees only their own. The API refuses all other users, also for their own
    /// requests. The list also has requests that were made through other configurations.
    /// </para>
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the user's login.
    /// </param>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">
    /// A filter or the token is blank, or the key cannot be one part of a path, such as a blank
    /// one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user does not have level 1, 2 or 3 in the configuration.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration, or no such object for a filter.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<AccessRequestListItem>> ListAccessRequestsAsync(
        string config,
        Secret elementsToken,
        ElementsAccessRequestListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            AsUser(new Call(Routes.Elements.ListAccessRequests, config), elementsToken),
            options,
            AccessRequestListItem.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all access requests that match and that the user can see, as
    /// <see cref="ListAccessRequestsAsync"/> does. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the user's login.
    /// </param>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The access requests.</returns>
    /// <exception cref="ArgumentException">
    /// A filter or the token is blank, or the key cannot be one part of a path, such as a blank
    /// one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user does not have level 1, 2 or 3 in the configuration.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration, or no such object for a filter.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<AccessRequestListItem> ListAllAccessRequestsAsync(
        string config,
        Secret elementsToken,
        ElementsAccessRequestListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            AsUser(new Call(Routes.Elements.ListAccessRequests, config), elementsToken),
            options,
            AccessRequestListItem.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Reads an access request. The API refuses this for a user who may not review it, also for the
    /// one who made it. <see cref="ListAccessRequestsAsync"/> returns the requests of that user if
    /// they have level 1, 2 or 3 in the configuration.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the user's login.
    /// </param>
    /// <param name="request">The ID of the access request.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">The user may not review the request.</exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or request.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> GetAccessRequestAsync(
        string config,
        Secret elementsToken,
        string request,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            AsUser(new Call(Routes.Elements.GetAccessRequest, config, request), elementsToken),
            AccessRequestRead.ReadJson,
            cancellationToken
        );

    /// <summary>Creates an access request for the user.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the user's login.
    /// </param>
    /// <param name="request">What the user asks for.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or the key cannot be one part of a path, such as a blank one, <c>..</c>
    /// or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The details name another tenant than that of the login.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration, or no such role, resource or resource instance.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The user already has an open request with the same details. After its review, the user can
    /// ask again.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> CreateAccessRequestAsync(
        string config,
        Secret elementsToken,
        AccessRequestUserCreate request,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            AsUser(new Call(Routes.Elements.CreateAccessRequest, config), elementsToken)
                .WithBody(request, AccessRequestUserCreate.WriteJson),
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
    /// <see cref="UpdateAccessRequestReviewerAsync"/>. A review without a comment removes the
    /// comment of that change.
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
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the reviewer's login.
    /// </param>
    /// <param name="request">The ID of the access request.</param>
    /// <param name="review">What the reviewer says, without a role.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The review has a role, the token is blank, or a key cannot be one part of a path, such as a
    /// blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user may not do this, or the request is not pending.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or request.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> ApproveAccessRequestAsync(
        string config,
        Secret elementsToken,
        string request,
        AccessRequestReview review,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.Elements.ApproveAccessRequest, config, request);
        return caller.SendAsync(
            AsUser(AccessRequestsService.WithApproval(call, review), elementsToken),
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
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the reviewer's login.
    /// </param>
    /// <param name="request">The ID of the access request.</param>
    /// <param name="review">What the reviewer says.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user may not do this, or the request is not pending.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or request.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> DenyAccessRequestAsync(
        string config,
        Secret elementsToken,
        string request,
        AccessRequestReviewDeny review,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            AsUser(new Call(Routes.Elements.DenyAccessRequest, config, request), elementsToken)
                .WithBody(review, AccessRequestReviewDeny.WriteJson),
            AccessRequestRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Cancels an access request. Only the user who made it can do this, while it is pending, and
    /// only with level 1, 2 or 3 in the configuration.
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
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the user's login.
    /// </param>
    /// <param name="request">The ID of the access request.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// Another user made the request, it is not pending, or the user does not have level 1, 2 or 3
    /// in the configuration.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or request.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> CancelAccessRequestAsync(
        string config,
        Secret elementsToken,
        string request,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            AsUser(new Call(Routes.Elements.CancelAccessRequest, config, request), elementsToken),
            AccessRequestRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes the comment of a pending access request, and the role that it asks for. If the
    /// review has a role, <see cref="ApproveAccessRequestAsync"/> then gives that role.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// Only a user who can approve the request with that role can do this. A review without a
    /// comment removes the earlier comment.
    /// </para>
    /// <para>
    /// After a change of the role, <see cref="AccessRequestsService.ListAsync"/> no longer returns
    /// the request, and approving it does not call the webhook of the configuration.
    /// <see cref="ListAccessRequestsAsync"/> still returns it.
    /// </para>
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the reviewer's login.
    /// </param>
    /// <param name="request">The ID of the access request.</param>
    /// <param name="review">What the reviewer says, and the new role if it changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The access request after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user may not do this, or the request is not pending.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or request.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AccessRequestRead> UpdateAccessRequestReviewerAsync(
        string config,
        Secret elementsToken,
        string request,
        AccessRequestReview review,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.Elements.UpdateAccessRequestReviewer, config, request);
        return caller.SendAsync(
            AsUser(call, elementsToken).WithBody(review, AccessRequestReview.WriteJson),
            AccessRequestRead.ReadJson,
            cancellationToken
        );
    }

    /// <summary>
    /// Reads one page of the operation approvals that the user can review, in the tenant that they
    /// logged in to. It leaves out what the user asked for, unless they can review it too.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// <see cref="Page{T}.TotalCount"/> also counts the approvals that the user cannot review, and
    /// a page can be empty before the last one. <see cref="ListAllOperationApprovalsAsync"/> reads
    /// past such a page. The list also has approvals that were asked for through other
    /// configurations.
    /// </para>
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the user's login.
    /// </param>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">
    /// A filter or the token is blank, or the key cannot be one part of a path, such as a blank
    /// one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration, or no such object for a filter.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<OperationApprovalListItem>> ListOperationApprovalsAsync(
        string config,
        Secret elementsToken,
        OperationApprovalListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            AsUser(new Call(Routes.Elements.ListOperationApprovals, config), elementsToken),
            options,
            OperationApprovalListItem.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all operation approvals that match and that the user can review, as
    /// <see cref="ListOperationApprovalsAsync"/> does. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the user's login.
    /// </param>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The operation approvals.</returns>
    /// <exception cref="ArgumentException">
    /// A filter or the token is blank, or the key cannot be one part of a path, such as a blank
    /// one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration, or no such object for a filter.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<OperationApprovalListItem> ListAllOperationApprovalsAsync(
        string config,
        Secret elementsToken,
        OperationApprovalListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            AsUser(new Call(Routes.Elements.ListOperationApprovals, config), elementsToken),
            options,
            OperationApprovalListItem.ReadJson,
            countsMissing: true,
            cancellationToken
        );

    /// <summary>
    /// Reads an operation approval, for the user who asked for it or for a reviewer.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the user's login.
    /// </param>
    /// <param name="approval">The ID of the operation approval.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The operation approval.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">The user may not read the approval.</exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or approval.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<OperationApprovalRead> GetOperationApprovalAsync(
        string config,
        Secret elementsToken,
        string approval,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            AsUser(new Call(Routes.Elements.GetOperationApproval, config, approval), elementsToken),
            OperationApprovalRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Creates an operation approval for the user. If the resource instance does not exist, the API
    /// creates it, with a random key if the details name no instance. Name the instance by its key:
    /// the API takes an ID for the key of a new object.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the user's login.
    /// </param>
    /// <param name="approval">What the user asks for.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The operation approval.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or the key cannot be one part of a path, such as a blank one, <c>..</c>
    /// or one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The details name another tenant than that of the login.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or resource.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The user already has an open operation approval for the same resource instance.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<OperationApprovalRead> CreateOperationApprovalAsync(
        string config,
        Secret elementsToken,
        OperationApprovalUserCreate approval,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            AsUser(new Call(Routes.Elements.CreateOperationApproval, config), elementsToken)
                .WithBody(approval, OperationApprovalUserCreate.WriteJson),
            OperationApprovalRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Approves an operation approval. The user who asked for it gets the role <c>_Approved_</c> on
    /// the resource instance, and keeps it until it is unassigned. A review without a comment
    /// removes the earlier one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// A reviewer is a user with the role <c>_Reviewer_</c> on the resource instance. The API
    /// refuses reviewers of their own request, and a request that is not pending.
    /// </para>
    /// <para>
    /// After a <see cref="PermitConnectionException"/>, a <see cref="PermitServerException"/> or a
    /// <see cref="PermitUnexpectedResponseException"/>, the API may have done it. The client does
    /// not send it again, so read the status first.
    /// </para>
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the reviewer's login.
    /// </param>
    /// <param name="approval">The ID of the operation approval.</param>
    /// <param name="review">What the reviewer says.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The operation approval after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user may not do this, or the request is not pending.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or approval.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<OperationApprovalRead> ApproveOperationApprovalAsync(
        string config,
        Secret elementsToken,
        string approval,
        OperationApprovalReview review,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.Elements.ApproveOperationApproval, config, approval);
        return SendReviewAsync(call, elementsToken, review, cancellationToken);
    }

    /// <summary>
    /// Denies an operation approval. The users who can approve it can also deny it. A review
    /// without a comment removes the earlier one.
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
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the reviewer's login.
    /// </param>
    /// <param name="approval">The ID of the operation approval.</param>
    /// <param name="review">What the reviewer says.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The operation approval after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user may not do this, or the request is not pending.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or approval.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<OperationApprovalRead> DenyOperationApprovalAsync(
        string config,
        Secret elementsToken,
        string approval,
        OperationApprovalReview review,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.Elements.DenyOperationApproval, config, approval);
        return SendReviewAsync(call, elementsToken, review, cancellationToken);
    }

    /// <summary>
    /// Cancels an operation approval. Only the user who asked for it can do this, while it is
    /// pending.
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
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the user's login.
    /// </param>
    /// <param name="approval">The ID of the operation approval.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The operation approval after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// Another user asked for it, or it is not pending.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or approval.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<OperationApprovalRead> CancelOperationApprovalAsync(
        string config,
        Secret elementsToken,
        string approval,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.Elements.CancelOperationApproval, config, approval);
        return caller.SendAsync(
            AsUser(call, elementsToken),
            OperationApprovalRead.ReadJson,
            cancellationToken
        );
    }

    /// <summary>
    /// Changes the comment of a pending operation approval. Only a reviewer can do this. A review
    /// without a comment removes the earlier one.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the Elements configuration.</param>
    /// <param name="elementsToken">
    /// The <see cref="ElementsLogin.ElementsToken"/> of the reviewer's login.
    /// </param>
    /// <param name="approval">The ID of the operation approval.</param>
    /// <param name="review">What the reviewer says.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The operation approval after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The token is blank, or a key cannot be one part of a path, such as a blank one, <c>..</c> or
    /// one with a slash.
    /// </exception>
    /// <exception cref="PermitUnauthorizedException">
    /// The token is not valid, or no longer valid. Log the user in again.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The user may not do this, or the request is not pending.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration or approval.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<OperationApprovalRead> UpdateOperationApprovalReviewerAsync(
        string config,
        Secret elementsToken,
        string approval,
        OperationApprovalReview review,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.Elements.UpdateOperationApprovalReviewer, config, approval);
        return SendReviewAsync(call, elementsToken, review, cancellationToken);
    }

    private Task<OperationApprovalRead> SendReviewAsync(
        Call call,
        Secret elementsToken,
        OperationApprovalReview review,
        CancellationToken cancellationToken
    ) =>
        caller.SendAsync(
            AsUser(call, elementsToken).WithBody(review, OperationApprovalReview.WriteJson),
            OperationApprovalRead.ReadJson,
            cancellationToken
        );

    /// <summary>Sends the token of the user in place of the API key.</summary>
    private static Call AsUser(Call call, Secret elementsToken)
    {
        ArgumentNullException.ThrowIfNull(elementsToken);
        return call with { Token = new ApiKey(elementsToken.Reveal(), nameof(elementsToken)) };
    }

    private static void WriteLogin(JsonOutput json, (string User, string Tenant) login)
    {
        var fields = json.Object(nameof(LoginAsUserAsync));
        fields.Required("tenant_id", login.Tenant, JsonOutput.Text);
        fields.Required("user_id", login.User, JsonOutput.Text);
        fields.End();
    }
}
