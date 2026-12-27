using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The Permit client. Create one for the whole application. It can be used by many threads.
/// </summary>
/// <remarks>
/// <see cref="WithScope"/> and <see cref="WithTimeout"/> return clients that share the connections
/// of this one. Disposing such a client ends its own calls and those of the clients that were made
/// from it, and no others. Disposing this one closes the connections, and so ends the calls of all.
/// </remarks>
public class Permit : IDisposable
{
    private readonly Caller caller;
    private readonly Decisions decisions;

    /// <summary>Creates a client. This sends no request.</summary>
    /// <param name="options">
    /// The settings. The client reads them only here. A setting that is null comes from its
    /// environment variable, if it has one.
    /// </param>
    /// <param name="loggerFactory">Receives the logs. Without it there are none.</param>
    /// <exception cref="ArgumentException">
    /// The API key is missing, or a setting is not valid. The message names the option or the
    /// environment variable.
    /// </exception>
    public Permit(PermitClientOptions options, ILoggerFactory? loggerFactory = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        var settings = ClientSettings.From(options, Environment.GetEnvironmentVariable);
        var logger = (loggerFactory ?? NullLoggerFactory.Instance).CreateLogger("PermitSDK");
        caller = new Caller(settings, logger);
        decisions = new Decisions(caller, settings.Decisions);
        ClientLog.Created(logger, settings);
    }

    /// <summary>
    /// Creates a client without settings, for test doubles. A method that the double does not
    /// override throws <see cref="InvalidOperationException"/>.
    /// </summary>
    protected Permit()
        : this(Caller.OfTestDouble, DecisionDefaults.OfTestDouble) { }

    private Permit(Caller caller, DecisionDefaults defaults)
    {
        this.caller = caller;
        decisions = new Decisions(caller, defaults);
    }

    /// <summary>The requests of users for access, with the API key.</summary>
    /// <remarks>
    /// Early access: the API may change, and this service with it, also in a minor release.
    /// </remarks>
    public virtual AccessRequestsService AccessRequests => new(caller);

    /// <summary>The API keys of the organization, for clients and PDPs.</summary>
    public virtual ApiKeysService ApiKeys => new(caller);

    /// <summary>The audit logs of an environment, with the decisions of its PDPs.</summary>
    public virtual AuditLogsService AuditLogs => new(caller);

    /// <summary>
    /// The AuthZEN Authorization API of the PDP, for an application that already uses its terms.
    /// </summary>
    public virtual AuthZenService AuthZen => new(caller, decisions.Defaults);

    /// <summary>The permissions of user sets on resource sets.</summary>
    public virtual ConditionSetRulesService ConditionSetRules => new(caller);

    /// <summary>The user sets and resource sets of an environment.</summary>
    public virtual ConditionSetsService ConditionSets => new(caller);

    /// <summary>
    /// The logins to Permit Elements, the user interfaces that you embed, and the access requests
    /// and operation approvals of a logged-in user.
    /// </summary>
    public virtual ElementsService Elements => new(caller);

    /// <summary>The configurations of Permit Elements.</summary>
    /// <remarks>
    /// Early access: the API may change, and this service with it, also in a minor release.
    /// </remarks>
    public virtual ElementsConfigsService ElementsConfigs => new(caller);

    /// <summary>The environments of a project, and the copies between them.</summary>
    public virtual EnvironmentsService Environments => new(caller);

    /// <summary>The groups of an environment, with their users and roles.</summary>
    public virtual GroupsService Groups => new(caller);

    /// <summary>The configurations of the PDPs of an environment.</summary>
    public virtual PdpsService Pdps => new(caller);

    /// <summary>The permissions that an organization sets and locks in several projects.</summary>
    /// <remarks>
    /// Early access: the API may change, and this service with it, also in a minor release.
    /// </remarks>
    public virtual PolicyGuardsService PolicyGuards => new(caller);

    /// <summary>The projects of the organization.</summary>
    public virtual ProjectsService Projects => new(caller);

    /// <summary>The configurations of the Permit proxy in an environment.</summary>
    public virtual ProxyConfigsService ProxyConfigs => new(caller);

    /// <summary>The relationship tuples, which connect resource instances with relations.</summary>
    public virtual RelationshipTuplesService RelationshipTuples => new(caller);

    /// <summary>The groups of actions of a resource.</summary>
    public virtual ResourceActionGroupsService ResourceActionGroups => new(caller);

    /// <summary>The actions of a resource.</summary>
    public virtual ResourceActionsService ResourceActions => new(caller);

    /// <summary>The attributes that instances of a resource can have.</summary>
    public virtual ResourceAttributesService ResourceAttributes => new(caller);

    /// <summary>
    /// The resource instances of an environment, which are the objects to protect.
    /// </summary>
    public virtual ResourceInstancesService ResourceInstances => new(caller);

    /// <summary>The relations of a resource to other resources.</summary>
    public virtual ResourceRelationsService ResourceRelations => new(caller);

    /// <summary>The roles of a resource, and their derivations.</summary>
    public virtual ResourceRolesService ResourceRoles => new(caller);

    /// <summary>The resources of an environment, which are types of objects to protect.</summary>
    public virtual ResourcesService Resources => new(caller);

    /// <summary>The roles that users have in tenants and on resource instances.</summary>
    public virtual RoleAssignmentsService RoleAssignments => new(caller);

    /// <summary>The tenant roles of an environment.</summary>
    public virtual RolesService Roles => new(caller);

    /// <summary>The tenants of an environment, and the users who belong to them.</summary>
    public virtual TenantsService Tenants => new(caller);

    /// <summary>The attributes that users can have.</summary>
    public virtual UserAttributesService UserAttributes => new(caller);

    /// <summary>The invites of people who are not yet users of a tenant.</summary>
    public virtual UserInvitesService UserInvites => new(caller);

    /// <summary>The users of an environment, and the roles that they have.</summary>
    public virtual UsersService Users => new(caller);

    /// <summary>
    /// Creates a client with the settings of the environment variables <c>PERMIT_API_KEY</c>,
    /// <c>PERMIT_API_URL</c> and <c>PERMIT_PDP_URL</c>. Only the first one is required.
    /// </summary>
    /// <param name="loggerFactory">Receives the logs. Without it there are none.</param>
    /// <returns>The client.</returns>
    /// <exception cref="ArgumentException">
    /// <c>PERMIT_API_KEY</c> is missing, or a variable is not valid.
    /// </exception>
    public static Permit FromEnvironment(ILoggerFactory? loggerFactory = null) =>
        new(new PermitClientOptions(), loggerFactory);

    /// <summary>
    /// Returns the project and the environment that calls to the Permit API act on. They are those
    /// of <see cref="WithScope"/> or of the options, and otherwise those of the API key. The first
    /// call that needs those of the key asks the API, and the client keeps the answer.
    /// </summary>
    /// <remarks>
    /// This checks the API key only if neither the options nor <see cref="WithScope"/> name a
    /// project, and only until it first succeeds. After that, and with a given project, it sends
    /// nothing. To check the key at startup in every case, read the environment with
    /// <see cref="EnvironmentsService.GetAsync"/>, which always asks the API.
    /// </remarks>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The scope.</returns>
    /// <exception cref="PermitException">The API gave no scope.</exception>
    public virtual Task<Scope> GetScopeAsync(CancellationToken cancellationToken = default) =>
        caller.GetScopeAsync(cancellationToken);

    /// <summary>
    /// Returns a client whose calls to the Permit API act on another project and environment. This
    /// sends no request, so it does not check that the API key can reach them. The PDP does not
    /// follow: it always decides with the data of the environment of its own API key. With
    /// <see cref="PermitClientOptions.FactsViaPdp"/>, the writes that would go through the PDP
    /// throw <see cref="InvalidOperationException"/>.
    /// </summary>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">The key or ID of the environment.</param>
    /// <returns>A client that shares the connections of this one.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    public virtual Permit WithScope(string project, string environment)
    {
        ClientSettings.CheckKey(project, nameof(project));
        ClientSettings.CheckKey(environment, nameof(environment));
        return new Permit(
            caller.WithScope(new Scope { Project = project, Environment = environment }),
            decisions.Defaults
        );
    }

    /// <summary>
    /// Returns a client with another time limit, for calls to the Permit API and to the PDP. The
    /// time of <see cref="PermitClientOptions.WaitForSync"/> still comes on top.
    /// </summary>
    /// <param name="timeout">
    /// The longest time for a whole call, from a millisecond to a day.
    /// </param>
    /// <returns>A client that shares the connections and the scope of this one.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The time limit is not in that range.
    /// </exception>
    public virtual Permit WithTimeout(TimeSpan timeout) =>
        new(
            caller.WithTimeout(ClientSettings.CheckLimit(timeout, nameof(timeout))),
            decisions.Defaults
        );

    /// <summary>
    /// Returns whether a user may do an action on a resource. The PDP decides.
    /// </summary>
    /// <example>
    /// <code>
    /// var document = new Resource("document") { Key = "report-7", Tenant = "acme" };
    /// if (await permit.CheckAsync("anna", "read", document))
    /// {
    ///     Console.WriteLine("anna may read the report");
    /// }
    /// </code>
    /// </example>
    /// <param name="user">The user, or the key of the user.</param>
    /// <param name="action">The key of the action, such as <c>read</c>.</param>
    /// <param name="resource">
    /// The object or the resource type. A text can be <c>document</c> or <c>document:report-7</c>.
    /// Without a tenant, the client uses <see cref="PermitClientOptions.DefaultTenant"/>.
    /// </param>
    /// <param name="context">
    /// Values for custom policy code. A rule that you make in Permit cannot read them. They win
    /// over <see cref="PermitClientOptions.Context"/>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>True if the PDP allows it, and false if it denies it.</returns>
    /// <exception cref="ArgumentException">
    /// An argument is blank, JSON does not have one of the values, or the resource has no tenant
    /// and the client has no default.
    /// </exception>
    /// <exception cref="PermitException">
    /// There is no decision. An error never looks like one: an application that wants to deny then
    /// catches this.
    /// </exception>
    public virtual Task<bool> CheckAsync(
        User user,
        string action,
        Resource resource,
        IReadOnlyDictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default
    ) =>
        decisions.CheckAsync(
            new CheckRequest(user, action, resource) { Context = context },
            cancellationToken
        );

    /// <summary>Makes several checks with one request.</summary>
    /// <remarks>
    /// Split a list of thousands of checks. If the PDP container needs more than 1 second for all
    /// checks of a request, it answers with an error. Its setting
    /// <c>PDP_OPA_CLIENT_QUERY_TIMEOUT</c> gives it more seconds. It always refuses a request of
    /// more than 2 MB, with status 413. A much longer one can also end with a
    /// <see cref="PermitConnectionException"/>, because the PDP closes the connection while the
    /// client still sends. The client sends the context again with each check, so a long one makes
    /// the request long.
    /// </remarks>
    /// <param name="checks">The checks. Without any, the client sends nothing.</param>
    /// <param name="context">
    /// Values for custom policy code in every check. A rule that you make in Permit cannot read
    /// them. <see cref="CheckRequest.Context"/> wins over them, and they win over
    /// <see cref="PermitClientOptions.Context"/>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>A decision for each check, in the same order.</returns>
    /// <exception cref="ArgumentException">
    /// JSON does not have one of the values, or a resource has no tenant and the client has no
    /// default. Then the client sends none of the checks.
    /// </exception>
    /// <exception cref="PermitUnexpectedResponseException">
    /// The reply does not have one decision for each check.
    /// </exception>
    /// <exception cref="PermitException">The call failed for another reason.</exception>
    public virtual Task<IReadOnlyList<bool>> BulkCheckAsync(
        IReadOnlyList<CheckRequest> checks,
        IReadOnlyDictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default
    ) => decisions.BulkCheckAsync(checks, context, cancellationToken);

    /// <summary>
    /// Returns the objects on which a user may do an action. It asks <see cref="BulkCheckAsync"/>
    /// once for all of them, so split a list of thousands.
    /// </summary>
    /// <example>
    /// <code>
    /// string[] reports = ["report-7", "report-8"];
    /// var visible = await permit.FilterObjectsAsync(
    ///     "anna",
    ///     "read",
    ///     reports,
    ///     report => new Resource("document") { Key = report, Tenant = "acme" }
    /// );
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of an object.</typeparam>
    /// <param name="user">The user, or the key of the user.</param>
    /// <param name="action">The key of the action, such as <c>read</c>.</param>
    /// <param name="objects">The objects. Without any, the client sends nothing.</param>
    /// <param name="resourceOf">Returns the resource that an object is in Permit.</param>
    /// <param name="context">
    /// Values for custom policy code. A rule that you make in Permit cannot read them. They win
    /// over <see cref="PermitClientOptions.Context"/>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The objects that the PDP allows, in the same order.</returns>
    /// <exception cref="ArgumentException">
    /// The action is blank, JSON does not have one of the values, or a resource has no tenant and
    /// the client has no default. Then the client asks for none of the objects.
    /// </exception>
    /// <exception cref="PermitException">
    /// The call failed, or the reply does not have one decision for each object.
    /// </exception>
    public virtual Task<IReadOnlyList<T>> FilterObjectsAsync<T>(
        User user,
        string action,
        IReadOnlyList<T> objects,
        Func<T, Resource> resourceOf,
        IReadOnlyDictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentNullException.ThrowIfNull(objects);
        ArgumentNullException.ThrowIfNull(resourceOf);
        T[] asked = [.. objects];
        CheckRequest[] checks =
        [
            .. asked.Select(item => new CheckRequest(user, action, resourceOf(item))),
        ];
        return Decisions.KeepAllowedAsync(
            asked,
            BulkCheckAsync(checks, context, cancellationToken)
        );
    }

    /// <summary>
    /// Returns the tenants in which a user may do an action on a resource. Only the PDP container
    /// serves this call. The cloud PDP does not, and there <see cref="GetUserPermissionsAsync"/>
    /// returns the permissions in every tenant.
    /// </summary>
    /// <remarks>
    /// The PDP decides for each tenant as if the object were in it, so the list can have a tenant
    /// that the object is not in. A container that has not loaded its policy yet returns none.
    /// </remarks>
    /// <param name="user">The user, or the key of the user.</param>
    /// <param name="action">The key of the action, such as <c>read</c>.</param>
    /// <param name="resource">The object or the resource type. Its tenant does not matter.</param>
    /// <param name="context">
    /// Values for custom policy code. A rule that you make in Permit cannot read them. They win
    /// over <see cref="PermitClientOptions.Context"/>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The tenants in which the PDP allows it.</returns>
    /// <exception cref="ArgumentException">
    /// An argument is blank, or JSON does not have one of the values.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<TenantDetails>> CheckInAllTenantsAsync(
        User user,
        string action,
        Resource resource,
        IReadOnlyDictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default
    ) =>
        decisions.CheckInAllTenantsAsync(
            new CheckRequest(user, action, resource) { Context = context },
            cancellationToken
        );

    /// <summary>
    /// Returns whether a user may send an HTTP request to a URL. The URL mapping rules of the
    /// environment say which action and which resource type that is. Only the PDP container serves
    /// this call. The cloud PDP does not.
    /// </summary>
    /// <remarks>
    /// The PDP denies a URL that no rule matches. It also denies every URL until it has loaded its
    /// policy.
    /// </remarks>
    /// <param name="user">The user, or the key of the user.</param>
    /// <param name="httpMethod">The HTTP method, such as <c>GET</c>.</param>
    /// <param name="url">The URL, such as <c>https://app.example.com/documents/7</c>.</param>
    /// <param name="tenant">The key of the tenant.</param>
    /// <param name="context">
    /// Values for custom policy code. A rule that you make in Permit cannot read them. They win
    /// over <see cref="PermitClientOptions.Context"/>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>True if the PDP allows it, and false if it denies it.</returns>
    /// <exception cref="ArgumentException">
    /// An argument is blank, or JSON does not have one of the values.
    /// </exception>
    /// <exception cref="PermitException">There is no decision.</exception>
#pragma warning disable CA1054 // The PDP compares the text with its rules, and a Uri can change it.
    public virtual Task<bool> CheckUrlAsync(
        User user,
        string httpMethod,
        string url,
        string tenant,
        IReadOnlyDictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default
    ) => decisions.CheckUrlAsync(user, httpMethod, url, tenant, context, cancellationToken);
#pragma warning restore CA1054

    /// <summary>Returns the permissions and the roles of a user.</summary>
    /// <remarks>
    /// <para>
    /// What a role in a tenant allows is in the entry of the tenant. If you filter by type, add the
    /// type <c>__tenant</c> as in the example. If you filter by object, add the tenant. Otherwise
    /// those permissions can be missing, also where <see cref="CheckAsync"/> returns true.
    /// </para>
    /// <para>
    /// The PDP container adds what attribute-based rules allow only if the context has
    /// <c>enable_abac_user_permissions</c> set to true, and only for the resource types of the
    /// query. The cloud PDP does not evaluate such rules.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var permissions = await permit.GetUserPermissionsAsync(
    ///     new UserPermissionsQuery("anna")
    ///     {
    ///         Tenants = ["acme"],
    ///         ResourceTypes = ["__tenant", "document"],
    ///     }
    /// );
    /// </code>
    /// </example>
    /// <param name="query">The user, and which tenants, objects and types to list.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The permissions by object, such as <c>__tenant:acme</c> for a tenant and
    /// <c>document:report-7</c> for an object. An empty result means that the query found no
    /// permissions. Its filters can be the reason.
    /// </returns>
    /// <exception cref="ArgumentException">JSON does not have one of the values.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyDictionary<string, ObjectPermissions>> GetUserPermissionsAsync(
        UserPermissionsQuery query,
        CancellationToken cancellationToken = default
    ) => decisions.GetUserPermissionsAsync(query, cancellationToken);

    /// <summary>
    /// Returns the tenants in which a user has a role. The cloud PDP can also list a tenant in
    /// which the user is only a member. The list is not a decision: ask <see cref="CheckAsync"/>
    /// before you allow anything.
    /// </summary>
    /// <remarks>
    /// The PDP container leaves out a tenant in which the user has no role, or only roles on single
    /// objects. The cloud PDP can list such a tenant. A container that has not loaded its policy
    /// yet returns no tenants.
    /// </remarks>
    /// <param name="user">The user, or the key of the user.</param>
    /// <param name="context">
    /// Values for the PDP. They win over <see cref="PermitClientOptions.Context"/>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The tenants.</returns>
    /// <exception cref="ArgumentException">JSON does not have one of the values.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<TenantDetails>> GetUserTenantsAsync(
        User user,
        IReadOnlyDictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default
    ) => decisions.GetUserTenantsAsync(user, context, cancellationToken);

    /// <summary>Returns the users who may do an action on a resource.</summary>
    /// <remarks>
    /// The PDP container adds a user whom only an attribute-based rule allows if the context has
    /// <c>enable_abac_authorized_users</c> set to true. It decides on such a rule without the
    /// context, so custom policy code that needs the context can lead to another result than in
    /// <see cref="CheckAsync"/>. The cloud PDP does not evaluate such rules.
    /// </remarks>
    /// <param name="action">The key of the action, such as <c>read</c>.</param>
    /// <param name="resource">
    /// The object or the resource type. A text can be <c>document</c> or <c>document:report-7</c>.
    /// Without a tenant, the client uses <see cref="PermitClientOptions.DefaultTenant"/>.
    /// </param>
    /// <param name="context">
    /// Values for the PDP. They win over <see cref="PermitClientOptions.Context"/>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The users, and what allows each of them.</returns>
    /// <exception cref="ArgumentException">
    /// The action is blank, JSON does not have one of the values, or the resource has no tenant
    /// and the client has no default.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AuthorizedUsers> GetAuthorizedUsersAsync(
        string action,
        Resource resource,
        IReadOnlyDictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default
    ) => decisions.GetAuthorizedUsersAsync(action, resource, context, cancellationToken);

    /// <summary>
    /// Returns one page of the role assignments that the PDP container holds. They are not a
    /// decision: ask <see cref="CheckAsync"/> before you allow anything. Only the PDP container
    /// serves this call. The cloud PDP does not.
    /// </summary>
    /// <param name="options">
    /// Which role assignments, and which page. Without <see cref="ListOptions.PerPage"/>, a page
    /// has up to 30.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page. The PDP does not say how many role assignments there are.</returns>
    /// <exception cref="ArgumentException">A filter is blank, or the page is not valid.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<LocalRoleAssignment>> ListLocalRoleAssignmentsAsync(
        LocalRoleAssignmentListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Client.ListLocalRoleAssignments),
            options,
            LocalRoleAssignment.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all role assignments that the PDP container holds, as
    /// <see cref="ListLocalRoleAssignmentsAsync"/> does for one page. Only a loop over them sends
    /// requests. Only the PDP container serves this call. The cloud PDP does not.
    /// </summary>
    /// <param name="options">Which role assignments, and the first page to read.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The role assignments.</returns>
    /// <exception cref="ArgumentException">A filter is blank, or the page is not valid.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<LocalRoleAssignment> ListAllLocalRoleAssignmentsAsync(
        LocalRoleAssignmentListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Client.ListLocalRoleAssignments),
            options,
            LocalRoleAssignment.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Closes the connections of the client. A call in progress or a later one throws
    /// <see cref="ObjectDisposedException"/>.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Closes the connections of the client.</summary>
    /// <param name="disposing">True when <see cref="Dispose()"/> calls it.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            caller.Dispose();
        }
    }
}
