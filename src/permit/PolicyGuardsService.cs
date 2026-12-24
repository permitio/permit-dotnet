using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Policy guards, which set permissions for several projects at once and lock them there. A guard
/// scope names the projects, and its rules are the permissions.
/// </summary>
/// <remarks>
/// <para>
/// Early access: the API may change, and this service with it, also in a minor release.
/// </para>
/// <para>
/// Guards belong to the organization of the API key. The project and the environment of the client
/// do not apply. The calls need an API key of the organization with admin access. With the key of a
/// project or an environment, the lists of scopes are empty without an error, also when there is a
/// scope. The other calls then throw <see cref="PermitForbiddenException"/> or
/// <see cref="PermitNotFoundException"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var shop = await permit.Projects.GetAsync("shop");
/// await permit.PolicyGuards.CreateScopeAsync(
///     new PolicyGuardScopeCreate
///     {
///         Key = "company",
///         PolicyGuardScopeDetails = [new PolicyGuardScopeDetailCreate { ProjectId = shop.Id }],
///     }
/// );
///
/// var viewersRead = new PolicyGuardRuleCreate
/// {
///     RoleKey = "viewer",
///     ResourceKey = "document",
///     ActionKey = "read",
///     IsAllowed = true,
/// };
/// var wait = TimeSpan.FromSeconds(20);
/// var task = await permit.PolicyGuards.CreateRuleAsync("company", viewersRead, wait);
/// Console.WriteLine($"The task has the status {task.Status.Value}");
///
/// // Check it in each environment of the projects.
/// var viewer = await permit.WithScope("shop", "production").Roles.GetAsync("viewer");
/// var canRead = viewer.Permissions?.Contains("document:read") is true;
/// Console.WriteLine($"Viewers can read documents: {canRead}");
/// </code>
/// </example>
public class PolicyGuardsService
{
    private readonly Caller caller;

    internal PolicyGuardsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected PolicyGuardsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the guard scopes.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page. It is empty if the API key is not one of the organization.</returns>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<PolicyGuardScopeRead>> ListScopesAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.PolicyGuards.ListScopes),
            options,
            PolicyGuardScopeRead.ReadJson,
            cancellationToken
        );

    /// <summary>Returns all guard scopes. Only a loop over them sends requests.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>
    /// The guard scopes. There are none if the API key is not one of the organization.
    /// </returns>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<PolicyGuardScopeRead> ListAllScopesAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.PolicyGuards.ListScopes),
            options,
            PolicyGuardScopeRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Reads a guard scope with its projects.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="scope">The key or ID of the guard scope.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The guard scope.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such guard scope.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<PolicyGuardScopeRead> GetScopeAsync(
        string scope,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.PolicyGuards.GetScope, scope),
            PolicyGuardScopeRead.ReadJson,
            cancellationToken
        );

    /// <summary>Creates a guard scope. An organization has at most one.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="scope">The guard scope to create, with its projects.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The new guard scope.</returns>
    /// <exception cref="PermitNotFoundException">There is no such project.</exception>
    /// <exception cref="PermitConflictException">
    /// The organization already has a guard scope.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<PolicyGuardScopeRead> CreateScopeAsync(
        PolicyGuardScopeCreate scope,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.PolicyGuards.CreateScope).WithBody(
                scope,
                PolicyGuardScopeCreate.WriteJson
            ),
            PolicyGuardScopeRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes a guard scope. After this, no project of the organization is guarded. The
    /// permissions that its rules gave stay in the projects, see <see cref="DeleteRuleAsync"/>.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="scope">The key or ID of the guard scope.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such guard scope, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteScopeAsync(
        string scope,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.PolicyGuards.DeleteScope, scope), cancellationToken);

    /// <summary>
    /// Adds a project to a guard scope. The API does this in a task. Check
    /// <see cref="TaskResultPolicyGuardScopeRead.Status"/>: a task that failed, or is not done when
    /// the wait ends, does not throw.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// The rules of the guard scope then apply to the project too. If one denies a permission,
    /// first delete the condition set rules of the project that allow it. Check the permissions as
    /// for <see cref="CreateRuleAsync"/>.
    /// </para>
    /// </remarks>
    /// <param name="scope">The key or ID of the guard scope.</param>
    /// <param name="project">The project to add.</param>
    /// <param name="wait">
    /// How long the API waits for the task, at most 60 seconds. With <see cref="TimeSpan.Zero"/> it
    /// answers at once. This time comes on top of the time limit of the call.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The task, with the guard scope if it is done. That one does not have its projects.
    /// <see cref="GetScopeAsync"/> returns them.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The wait is negative or longer than 60 seconds.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such guard scope or project.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The guard scope already has the project.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<TaskResultPolicyGuardScopeRead> AssociateProjectAsync(
        string scope,
        PolicyGuardScopeAssociate project,
        TimeSpan wait,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.PolicyGuards.AssociateProject, scope)
                .WithBody(project, PolicyGuardScopeAssociate.WriteJson)
                .WithTaskWait(wait),
            TaskResultPolicyGuardScopeRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Removes a project from a guard scope. The permissions that the rules gave stay in the
    /// project, see <see cref="DeleteRuleAsync"/>.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="scope">The key or ID of the guard scope.</param>
    /// <param name="project">The project to remove.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such guard scope or project, or the scope does not have the project. If the
    /// reply to a first attempt was lost, that attempt can also have removed it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DisassociateProjectAsync(
        string scope,
        PolicyGuardScopeAssociate project,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.PolicyGuards.DisassociateProject, scope).WithBody(
                project,
                PolicyGuardScopeAssociate.WriteJson
            ),
            cancellationToken
        );

    /// <summary>Reads one page of the rules of a guard scope.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="scope">The key or ID of the guard scope.</param>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such guard scope.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<PolicyGuardRuleRead>> ListRulesAsync(
        string scope,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.PolicyGuards.ListRules, scope),
            options,
            PolicyGuardRuleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all rules of a guard scope. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="scope">The key or ID of the guard scope.</param>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The rules.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such guard scope.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<PolicyGuardRuleRead> ListAllRulesAsync(
        string scope,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.PolicyGuards.ListRules, scope),
            options,
            PolicyGuardRuleRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Creates a rule, which allows or denies a permission in every project of the guard scope and
    /// locks it there. The API does this in a task. Check
    /// <see cref="TaskResultPolicyGuardScopeRead.Status"/>: a task that failed, or is not done when
    /// the wait ends, does not throw.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// Before you deny a permission, delete the condition set rules that allow it, with
    /// <see cref="ConditionSetRulesService.DeleteAsync"/>. The guard then also protects the user
    /// set and the resource set.
    /// </para>
    /// <para>
    /// Check the permission in each environment of the projects before you rely on the rule. Use
    /// <see cref="RolesService.GetAsync"/> for a role, and
    /// <see cref="ConditionSetRulesService.ListAllAsync"/> for a user set or a resource set. If an
    /// environment does not have the role, the resource, the action or a set of the rule, Permit
    /// creates it there.
    /// </para>
    /// <para>
    /// If a permission is not as you want it, apply the rules to the project again: call
    /// <see cref="DisassociateProjectAsync"/>, and then <see cref="AssociateProjectAsync"/> with a
    /// wait. Between the two calls, the project is not guarded.
    /// </para>
    /// <para>
    /// The rule needs a role or a user set, not both, also if it has a resource set. Use only
    /// letters, digits, <c>-</c> and <c>_</c> in its keys and in the names of its attributes. The
    /// name of an attribute stands alone, without <c>user.</c> or <c>resource.</c> before it, see
    /// <see cref="PolicyGuardConditionSet.Attribute"/>.
    /// </para>
    /// </remarks>
    /// <param name="scope">The key or ID of the guard scope.</param>
    /// <param name="rule">The rule to create.</param>
    /// <param name="wait">
    /// How long the API waits for the task, at most 60 seconds. With <see cref="TimeSpan.Zero"/> it
    /// answers at once. This time comes on top of the time limit of the call.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The task, with the guard scope if it is done. That one does not have its projects.
    /// <see cref="GetScopeAsync"/> returns them.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The wait is negative or longer than 60 seconds.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such guard scope.</exception>
    /// <exception cref="PermitConflictException">
    /// The scope already has this rule, also with another
    /// <see cref="PolicyGuardRuleCreate.IsAllowed"/>, or one that only has a set more. Delete that
    /// rule first.
    /// </exception>
    /// <exception cref="PermitServerException">
    /// The API failed. It does so, and creates nothing, if the scope has several rules that only
    /// have a set more.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<TaskResultPolicyGuardScopeRead> CreateRuleAsync(
        string scope,
        PolicyGuardRuleCreate rule,
        TimeSpan wait,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.PolicyGuards.CreateRule, scope)
                .WithBody(rule, PolicyGuardRuleCreate.WriteJson)
                .WithTaskWait(wait),
            TaskResultPolicyGuardScopeRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes the rule for a permission. Name the role and every set, as the rule has them. If a
    /// set is left out, the API can delete a rule that has one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// This does not undo what the rule did. A permission that it gave stays in the projects. To
    /// take it away, use <see cref="RolesService.RemovePermissionsAsync"/> or
    /// <see cref="ConditionSetRulesService.DeleteAsync"/> in each environment.
    /// </para>
    /// </remarks>
    /// <param name="scope">The key or ID of the guard scope.</param>
    /// <param name="rule">The permission, with the role or the sets of the rule.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such guard scope or rule. If the reply to a first attempt was lost, that attempt
    /// can also have deleted the rule.
    /// </exception>
    /// <exception cref="PermitServerException">
    /// The API failed. It does so, and deletes nothing, if a set is left out and several rules fit.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteRuleAsync(
        string scope,
        PolicyGuardRuleItem rule,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.PolicyGuards.DeleteRule, scope).WithBody(
                rule,
                PolicyGuardRuleItem.WriteJson
            ),
            cancellationToken
        );
}
