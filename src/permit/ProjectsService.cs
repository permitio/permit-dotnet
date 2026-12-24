using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The projects of the organization. Each one has environments, see
/// <see cref="EnvironmentsService"/>.
/// </summary>
/// <remarks>
/// Each method takes the project that it acts on, and <see cref="Permit.WithScope"/> does not
/// change it. The API key of an organization works for all its projects, and only such a key can
/// create one. The key of a project or an environment works for its own project. A change needs a
/// key with write or admin access.
/// </remarks>
/// <example>
/// <code>
/// var shop = await permit.Projects.CreateAsync(
///     new ProjectCreate
///     {
///         Key = "shop",
///         Name = "Shop",
///         InitialEnvironments =
///         [
///             new EnvironmentCreate { Key = "staging", Name = "Staging" },
///             new EnvironmentCreate { Key = "production", Name = "Production" },
///         ],
///     }
/// );
/// await foreach (var environment in permit.Environments.ListAllAsync(shop.Key))
/// {
///     Console.WriteLine($"{shop.Key} has the environment {environment.Key}");
/// }
/// </code>
/// </example>
public class ProjectsService
{
    private readonly Caller caller;

    internal ProjectsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ProjectsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the projects that the API key can read.</summary>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page, without a total count.</returns>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ProjectRead>> ListAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Projects.List),
            options,
            ProjectRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all projects that the API key can read. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// The API sorts them by their last change. If a project changes during a loop over several
    /// pages, the loop can miss a project or give one twice.
    /// </remarks>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The projects.</returns>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ProjectRead> ListAllAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Projects.List),
            options,
            ProjectRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Creates a project. It gets environments with the keys <c>dev</c> and <c>production</c>,
    /// unless <see cref="ProjectCreate.InitialEnvironments"/> names others. An empty list creates
    /// none.
    /// </summary>
    /// <param name="project">The project to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The project that was created.</returns>
    /// <exception cref="PermitConflictException">
    /// The organization already has a project with this key.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key cannot create projects.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ProjectRead> CreateAsync(
        ProjectCreate project,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Projects.Create)
                .WithBody(project, ProjectCreate.WriteJson)
                .WithPossibleSecrets(),
            ProjectRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads a project.</summary>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The project.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such project.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ProjectRead> GetAsync(
        string project,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Projects.Get, project),
            ProjectRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes a project. Properties that are null in the update stay as they are.
    /// </summary>
    /// <remarks>
    /// The <see cref="ProjectUpdate.Settings"/> replace all settings of the project, so also send
    /// the ones to keep.
    /// </remarks>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The project after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key cannot change the project, or a
    /// <see cref="PolicyGuardsService">policy guard</see> protects one of its environments and the
    /// update changes the policy repository.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such project.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ProjectRead> UpdateAsync(
        string project,
        ProjectUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Projects.Update, project)
                .WithBody(update, ProjectUpdate.WriteJson)
                .WithPossibleSecrets(),
            ProjectRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes a project with all its environments and their data. Their API keys stop working.
    /// </summary>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key cannot delete the project, or a <see cref="PolicyGuardsService">policy
    /// guard</see> protects one of its environments. Nothing was deleted.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such project, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string project,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.Projects.Delete, project), cancellationToken);
}
