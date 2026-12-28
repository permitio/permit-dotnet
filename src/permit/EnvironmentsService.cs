using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The environments of a project. <see cref="CopyAsync"/> and <see cref="StartCopyAsync"/> copy the
/// policy of one environment into another.
/// </summary>
/// <remarks>
/// Each method takes the project and the environment that it acts on, and
/// <see cref="Permit.WithScope"/> does not change them. The API key of an organization works for
/// every project, and the key of a project for the environments of that project. The key of an
/// environment works only for that environment, and cannot create or copy one. A change needs a key
/// with write or admin access.
/// </remarks>
public class EnvironmentsService
{
    private readonly Caller caller;

    internal EnvironmentsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected EnvironmentsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Reads one page of the environments of a project. It leaves out those that the API key cannot
    /// read, and is empty if there is no such project.
    /// </summary>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page, without a total count.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<EnvironmentRead>> ListAsync(
        string project,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Environments.List, project),
            options,
            EnvironmentRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all environments of a project that the API key can read, and none if there is no
    /// such project. Only a loop over them sends requests.
    /// </summary>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The environments.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<EnvironmentRead> ListAllAsync(
        string project,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Environments.List, project),
            options,
            EnvironmentRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates an environment.</summary>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">The environment to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The environment that was created.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The project already has an environment with this key.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key cannot create environments in the project.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such project.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<EnvironmentRead> CreateAsync(
        string project,
        EnvironmentCreate environment,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Environments.Create, project)
                .WithBody(environment, EnvironmentCreate.WriteJson)
                .WithPossibleSecrets(),
            EnvironmentRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads an environment.</summary>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">The key or ID of the environment.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The environment.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such environment.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<EnvironmentRead> GetAsync(
        string project,
        string environment,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Environments.Get, project, environment),
            EnvironmentRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes an environment. Properties that are null in the update stay as they are.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The <see cref="EnvironmentUpdate.Settings"/> replace all settings of the environment, so
    /// also send the ones to keep.
    /// </para>
    /// <para>
    /// The <see cref="EnvironmentUpdate.Jwks"/> replace the old config too, so send its URL or keys
    /// and its TTL again. Only the issuer, the audience and the user key claim stay if they are
    /// null.
    /// </para>
    /// </remarks>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">The key or ID of the environment.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The environment after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key cannot change the environment, or a
    /// <see cref="PolicyGuardsService">policy guard</see> protects it.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such environment.</exception>
    /// <exception cref="PermitConflictException">
    /// The GitOps setup of the project fixes the branch name of the environment.
    /// </exception>
    /// <exception cref="PermitValidationException">
    /// The API does not accept a value, such as a JWKS config without a URL and without keys.
    /// </exception>
    /// <exception cref="PermitApiException">
    /// The call failed, for example with status 400 because the API cannot read the keys at the URL
    /// of the JWKS config.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<EnvironmentRead> UpdateAsync(
        string project,
        string environment,
        EnvironmentUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Environments.Update, project, environment)
                .WithBody(update, EnvironmentUpdate.WriteJson)
                .WithPossibleSecrets(),
            EnvironmentRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes an environment with all its data. Its API keys stop working.
    /// </summary>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">The key or ID of the environment.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key cannot delete the environment, or a
    /// <see cref="PolicyGuardsService">policy guard</see> protects it.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such environment, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string project,
        string environment,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Environments.Delete, project, environment),
            cancellationToken
        );

    /// <summary>
    /// Reads an environment with its statistics, such as the number of users, and its PDPs. The
    /// PDPs come without their API keys. <see cref="ApiKeysService.GetEnvironmentKeyAsync"/>
    /// returns the key of the environment.
    /// </summary>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">The key or ID of the environment.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The environment with its statistics.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key cannot change the environment, which this call needs too.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such environment.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<EnvironmentWithStatistics> GetStatsAsync(
        string project,
        string environment,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Environments.GetStats, project, environment),
            EnvironmentWithStatistics.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Copies an environment into a new or an existing environment of the same project, and waits
    /// for the end of the copy.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A copy can take longer than the time limit of the client, and can still end after it.
    /// <see cref="StartCopyAsync"/> does not have this limit.
    /// </para>
    /// <para>
    /// It copies the policy: resources, roles, condition sets and their rules, relations and role
    /// derivations. Without a <see cref="EnvironmentCopy.Scope"/> it copies all of them. It does
    /// not copy users, tenants or role assignments.
    /// </para>
    /// <para>
    /// A copy into an existing environment with
    /// <see cref="EnvironmentCopyConflictStrategy.Overwrite"/> cannot be undone. Objects with the
    /// same key get the values of the source, and lose what the source does not have. Resources
    /// lose attributes, actions with the permissions and rules on them, and relations between them
    /// with their relationship tuples. Roles lose permissions and role derivations, and condition
    /// sets lose rules. A built-in resource such as <c>__user</c> keeps its own, unless the scope
    /// names it.
    /// </para>
    /// <para>
    /// Resources and roles that only the target has stay. So do condition sets, unless the copy
    /// sets <see cref="EnvironmentCopy.DeleteTargetOnlyConditionSets"/>, which works with both
    /// strategies.
    /// </para>
    /// <para>
    /// The default, <see cref="EnvironmentCopyConflictStrategy.Fail"/>, changes nothing if it finds
    /// a conflict. It does not copy custom policy files into an existing environment. A role that
    /// both environments have is not a conflict by itself. It gets the name and the description of
    /// the source, and each permission that only the source has, so its users in the target can do
    /// more than before. It is a conflict if its attributes have other values, or if it would lose
    /// a permission.
    /// </para>
    /// </remarks>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">The key or ID of the environment to copy from.</param>
    /// <param name="copy">The environment to copy into, and what to copy.</param>
    /// <param name="cancellationToken">Ends the call. The copy can still end.</param>
    /// <returns>The environment that was copied into.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// Nothing was copied. The target has an object that is a conflict, another copy into the
    /// target is running, or there is already an environment with the key of the new one. Or the
    /// scope leaves out what a copied object needs, such as the parent of a condition set. Or a
    /// condition set of the target that is not in the copy could not take the type of a copied
    /// attribute, or would have conditions that a PDP cannot evaluate.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key cannot copy or cannot delete the condition sets, or a
    /// <see cref="PolicyGuardsService">policy guard</see> protects an object that the copy would
    /// change.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such environment.</exception>
    /// <exception cref="PermitServerException">
    /// The call failed, for example with status 503 because other changes in the target kept the
    /// copy waiting. Then try again.
    /// </exception>
    /// <exception cref="PermitApiException">
    /// The call failed, for example with status 400 because the copy names no target or two of
    /// them, or 406 because a condition set of the source has a parent that does not fit.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<EnvironmentRead> CopyAsync(
        string project,
        string environment,
        EnvironmentCopy copy,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Environments.Copy, project, environment)
                .WithBody(copy, EnvironmentCopy.WriteJson)
                .WithPossibleSecrets(),
            EnvironmentRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Starts a copy and does not wait for its end, unless you ask for it.
    /// <see cref="CopyAsync"/> says what a copy does, and what an existing target loses.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Call <see cref="GetCopyResultAsync"/> until the status is no longer
    /// <see cref="TaskResultStatus.Processing"/>. A copy that failed does not throw, also for a
    /// conflict: check <see cref="TaskResultEnvironmentRead.Status"/> and
    /// <see cref="TaskResultEnvironmentRead.Error"/>.
    /// </para>
    /// <para>
    /// Stop after 30 minutes, as the example does. A copy that was interrupted can keep the status
    /// <see cref="TaskResultStatus.Processing"/> for about a day. Look at the target before you
    /// copy again.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var environments = permit.Environments;
    /// var preview = new EnvironmentCreate { Key = "preview", Name = "Preview" };
    /// var target = new EnvironmentCopyTarget { NewEnvironment = preview };
    /// var copy = new EnvironmentCopy { TargetEnvironment = target };
    /// var wait = TimeSpan.FromSeconds(20);
    /// using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(30));
    /// var task = await environments.StartCopyAsync("shop", "staging", copy, wait, limit.Token);
    /// while (task.Status == TaskResultStatus.Processing)
    /// {
    ///     task = await environments.GetCopyResultAsync(
    ///         "shop",
    ///         "staging",
    ///         task.TaskId,
    ///         wait,
    ///         limit.Token
    ///     );
    /// }
    /// if (task.Status != TaskResultStatus.Success)
    /// {
    ///     throw new InvalidOperationException($"The copy failed: {task.Error?.Message}");
    /// }
    /// </code>
    /// </example>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">The key or ID of the environment to copy from.</param>
    /// <param name="copy">The environment to copy into, and what to copy.</param>
    /// <param name="wait">
    /// How long the API waits for the end of the copy, at most 60 seconds. With
    /// <see cref="TimeSpan.Zero"/>, the default, it answers at once. This time comes on top of the
    /// time limit of the call.
    /// </param>
    /// <param name="cancellationToken">Ends the call. A copy that has started goes on.</param>
    /// <returns>The task, with the ID to read its result with.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The wait is negative or longer than 60 seconds.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key cannot copy or cannot delete the condition sets.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such environment.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<TaskResultEnvironmentRead> StartCopyAsync(
        string project,
        string environment,
        EnvironmentCopy copy,
        TimeSpan wait = default,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Environments.StartCopy, project, environment)
                .WithBody(copy, EnvironmentCopy.WriteJson)
                .WithPossibleSecrets()
                .WithTaskWait(wait),
            TaskResultEnvironmentRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads how far a copy is, and its result once it has ended.</summary>
    /// <remarks>
    /// A copy that failed does not throw: check <see cref="TaskResultEnvironmentRead.Status"/> and
    /// <see cref="TaskResultEnvironmentRead.Error"/>.
    /// </remarks>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">
    /// The key or ID of the environment that the copy was started from.
    /// </param>
    /// <param name="taskId">
    /// The <see cref="TaskResultEnvironmentRead.TaskId"/> that <see cref="StartCopyAsync"/>
    /// returned.
    /// </param>
    /// <param name="wait">
    /// How long the API waits for the end of the copy, at most 60 seconds. With
    /// <see cref="TimeSpan.Zero"/>, the default, it answers at once. This time comes on top of the
    /// time limit of the call.
    /// </param>
    /// <param name="cancellationToken">Ends the call. The copy goes on.</param>
    /// <returns>The task, with the environment that was copied into if it succeeded.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The wait is negative or longer than 60 seconds.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// This environment has no such task, or the target no longer exists. The API keeps a task for
    /// about a day.
    /// </exception>
    /// <exception cref="PermitForbiddenException">The API key cannot copy.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<TaskResultEnvironmentRead> GetCopyResultAsync(
        string project,
        string environment,
        string taskId,
        TimeSpan wait = default,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Environments.GetCopyResult, project, environment, taskId).WithTaskWait(
                wait
            ),
            TaskResultEnvironmentRead.ReadJson,
            cancellationToken
        );
}
