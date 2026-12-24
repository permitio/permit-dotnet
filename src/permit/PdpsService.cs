using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The configurations of the PDPs of an environment. A refresh tells PDPs to read all their data
/// again now, for example after a change in an external data source.
/// </summary>
/// <example>
/// <code>
/// await foreach (var pdp in permit.Pdps.ListAllAsync())
/// {
///     Console.WriteLine($"Found the PDP {pdp.Name}");
/// }
///
/// // The API answers at once. The PDPs read their data after that.
/// var reason = new PdpDataRefreshRequest { Reason = "The staff list changed" };
/// var refresh = await permit.Pdps.RefreshAllAsync(reason);
/// Console.WriteLine($"Told {refresh.PdpIds.Count} PDPs to refresh");
/// </code>
/// </example>
public class PdpsService
{
    private readonly Caller caller;

    internal PdpsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected PdpsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the PDP configurations.</summary>
    /// <remarks>
    /// They do not have the API keys of the PDPs.
    /// <see cref="ApiKeysService.GetEnvironmentKeyAsync"/> returns the key of an environment.
    /// </remarks>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<PdpConfigRead>> ListAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Pdps.List),
            options,
            PdpConfigRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all PDP configurations. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// They do not have the API keys of the PDPs.
    /// <see cref="ApiKeysService.GetEnvironmentKeyAsync"/> returns the key of an environment.
    /// </remarks>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The configurations.</returns>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<PdpConfigRead> ListAllAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Pdps.List),
            options,
            PdpConfigRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Tells every PDP of the environment to read its data again. This does not wait until they
    /// have done so.
    /// </summary>
    /// <remarks>
    /// The client needs an API key with write or admin access to the environment. Without admin
    /// access, which the environment's own key normally lacks, the call leaves out the
    /// configurations of admin keys that <see cref="ApiKeysService.CreateAsync"/> created, and does
    /// not throw. The <see cref="PdpDataRefreshResponse.PdpIds"/> are those that it refreshes.
    /// </remarks>
    /// <param name="request">
    /// The reason, which the logs show. The API refuses a
    /// <see cref="PdpDataRefreshRequest.ShardId"/> here.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The ID of the refresh, and the IDs of the PDP configurations that it is for.
    /// </returns>
    /// <exception cref="PermitForbiddenException">
    /// The API key cannot refresh any of the configurations.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// The environment has no PDP configuration.
    /// </exception>
    /// <exception cref="PermitValidationException">
    /// The request has a shard, or the environment has too many PDP configurations to refresh at
    /// once.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<PdpDataRefreshResponse> RefreshAllAsync(
        PdpDataRefreshRequest request,
        CancellationToken cancellationToken = default
    ) => SendAsync(new Call(Routes.Pdps.RefreshAll), request, cancellationToken);

    /// <summary>
    /// Tells the PDPs of one configuration to read their data again. This does not wait until they
    /// have done so.
    /// </summary>
    /// <remarks>
    /// The client needs an API key with write or admin access to the environment.
    /// </remarks>
    /// <param name="pdpId">The ID of the PDP configuration.</param>
    /// <param name="request">
    /// The reason, which the logs show, and the shard to refresh. Without a shard, all of them read
    /// their data again.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The ID of the refresh, and the ID of the PDP configuration.</returns>
    /// <exception cref="ArgumentException">
    /// The ID cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key has no write access. Or it has no admin access, and the configuration is that of
    /// an admin key that <see cref="ApiKeysService.CreateAsync"/> created.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such PDP configuration, or it is one that the API does not refresh.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<PdpDataRefreshResponse> RefreshAsync(
        string pdpId,
        PdpDataRefreshRequest request,
        CancellationToken cancellationToken = default
    ) => SendAsync(new Call(Routes.Pdps.Refresh, pdpId), request, cancellationToken);

    private Task<PdpDataRefreshResponse> SendAsync(
        Call call,
        PdpDataRefreshRequest request,
        CancellationToken cancellationToken
    ) =>
        caller.SendAsync(
            call.WithBody(request, PdpDataRefreshRequest.WriteJson),
            PdpDataRefreshResponse.ReadJson,
            cancellationToken
        );
}
