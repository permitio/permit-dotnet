using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The configurations of Permit Elements. Each one is a user interface that you embed, with the
/// roles that can use it.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this service with it, also in a minor release.
/// </remarks>
/// <example>
/// <code>
/// var members = await permit.ElementsConfigs.CreateAsync(
///     new ElementsConfigCreate
///     {
///         Key = "members",
///         Name = "Members",
///         ElementsType = ElementsType.UserManagement,
///         RolesToLevels = new Dictionary&lt;string, IReadOnlyList&lt;string>>
///         {
///             ["LEVEL_1"] = ["admin"],
///         },
///         Settings = new Dictionary&lt;string, object?>(),
///     }
/// );
/// Console.WriteLine($"{members.Name} is a {members.ElementsType.Value}");
/// </code>
/// </example>
public class ElementsConfigsService
{
    private readonly Caller caller;

    internal ElementsConfigsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ElementsConfigsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the configurations.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ElementsConfigRead>> ListAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ElementsConfigs.List),
            options,
            ElementsConfigRead.ReadJson,
            cancellationToken
        );

    /// <summary>Returns all configurations. Only a loop over them sends requests.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The configurations.</returns>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ElementsConfigRead> ListAllAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ElementsConfigs.List),
            options,
            ElementsConfigRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates a configuration.</summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// A configuration for operation approvals needs the key of a resource as <c>resource</c> in
    /// its settings. The API then adds the roles that it needs to that resource.
    /// </para>
    /// </remarks>
    /// <param name="config">The configuration to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The configuration that was created. Its <see cref="ElementsConfigRead.RolesToLevels"/> does
    /// not have the roles yet. <see cref="GetAsync"/> returns them.
    /// </returns>
    /// <exception cref="PermitConflictException">
    /// There is already a configuration with this key.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such role or resource.</exception>
    /// <exception cref="PermitValidationException">
    /// The API does not accept a value, such as settings for operation approvals without a
    /// resource.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ElementsConfigRead> CreateAsync(
        ElementsConfigCreate config,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.ElementsConfigs.Create).WithBody(
            config,
            ElementsConfigCreate.WriteJson
        );
        return SendAsync(call, config.Webhook?.BearerToken, cancellationToken);
    }

    /// <summary>Reads a configuration.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the configuration.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The configuration.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such configuration.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ElementsConfigRead> GetAsync(
        string config,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ElementsConfigs.Get, config),
            ElementsConfigRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes a configuration. Properties that are null in the update stay as they are.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </para>
    /// <para>
    /// The <see cref="ElementsConfigUpdate.Settings"/> replace all settings of the configuration,
    /// so also send the ones to keep.
    /// </para>
    /// <para>
    /// A role that <see cref="ElementsConfigUpdate.RolesToLevels"/> leaves out keeps its level. To
    /// take the level away, list the role under <c>HIDDEN</c>.
    /// </para>
    /// <para>
    /// Do not change the <see cref="ElementsConfigUpdate.ElementsType"/> of a configuration whose
    /// roles have levels. Create a new configuration instead.
    /// </para>
    /// <para>
    /// A webhook replaces both the URL and the token of the old one, so a webhook without a token
    /// removes the token.
    /// </para>
    /// </remarks>
    /// <param name="config">The key or ID of the configuration.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The configuration after the change. Its <see cref="ElementsConfigRead.RolesToLevels"/>
    /// leaves out the roles that had no level before. <see cref="GetAsync"/> returns them.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration, role or resource.
    /// </exception>
    /// <exception cref="PermitValidationException">
    /// The API does not accept a value, such as settings for operation approvals without a
    /// resource.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ElementsConfigRead> UpdateAsync(
        string config,
        ElementsConfigUpdate update,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.ElementsConfigs.Update, config).WithBody(
            update,
            ElementsConfigUpdate.WriteJson
        );
        return SendAsync(call, update.Webhook?.BearerToken, cancellationToken);
    }

    /// <summary>Deletes a configuration.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="config">The key or ID of the configuration.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such configuration, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(string config, CancellationToken cancellationToken = default) =>
        caller.SendAsync(new Call(Routes.ElementsConfigs.Delete, config), cancellationToken);

    /// <summary>
    /// Sends a configuration. The URL of a webhook and the settings can hold a credential too, but
    /// one setting is the key of a resource, and the API names it if there is no such resource.
    /// </summary>
    private Task<ElementsConfigRead> SendAsync(
        Call call,
        Secret? webhookToken,
        CancellationToken cancellationToken
    ) =>
        caller.SendAsync(
            call.WithPossibleSecrets(shownSetting: "resource") with
            {
                Secrets = [webhookToken?.Reveal()],
            },
            ElementsConfigRead.ReadJson,
            cancellationToken
        );
}
