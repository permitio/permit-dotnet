using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The API keys of an organization. The project and the environment of the client do not matter
/// here.
/// </summary>
/// <remarks>
/// <para>
/// To read, create, delete or rotate a key, the client needs an API key with admin access to the
/// organization, project or environment that the key is for. <see cref="ListAsync"/> and
/// <see cref="GetEnvironmentKeyAsync"/> say what they need.
/// </para>
/// <para>
/// The secret of a key is a <see cref="Secret"/>. It is hidden in a text and in JSON, and
/// <see cref="Secret.Reveal"/> returns it.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var key = await permit.ApiKeys.GetEnvironmentKeyAsync("shop", "staging");
/// if (key.Secret is null)
/// {
///     throw new InvalidOperationException("The reply has no secret");
/// }
/// var options = new PermitClientOptions { ApiKey = key.Secret.Reveal() };
/// using var staging = new Permit(options);
/// await staging.Users.SyncAsync(new UserCreate { Key = "anna" });
/// </code>
/// </example>
public class ApiKeysService
{
    private readonly Caller caller;

    internal ApiKeysService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ApiKeysService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Reads one page of the API keys, without their secrets. <see cref="GetAsync"/> returns the
    /// secret of a key.
    /// </summary>
    /// <remarks>The client needs an API key with admin access to the whole organization.</remarks>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ApiKeyRead>> ListAsync(
        ApiKeyListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ApiKeys.List),
            options,
            ApiKeyRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all API keys, without their secrets. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>The client needs an API key with admin access to the whole organization.</remarks>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The keys.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ApiKeyRead> ListAllAsync(
        ApiKeyListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ApiKeys.List),
            options,
            ApiKeyRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates an API key.</summary>
    /// <remarks>
    /// With a key of an environment that has write or admin access, the API also creates a PDP
    /// configuration, which <see cref="PdpsService.ListAsync"/> returns.
    /// </remarks>
    /// <param name="apiKey">The key to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The key that was created, with its secret.</returns>
    /// <exception cref="PermitForbiddenException">
    /// The client has no admin access to what the key is for.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such project or environment.
    /// </exception>
    /// <exception cref="PermitApiException">
    /// The call failed, for example with status 400 because the environment is not in the project.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ApiKeyRead> CreateAsync(
        ApiKeyCreate apiKey,
        CancellationToken cancellationToken = default
    ) =>
        SendAsync(
            new Call(Routes.ApiKeys.Create).WithBody(apiKey, ApiKeyCreate.WriteJson),
            cancellationToken
        );

    /// <summary>Reads an API key with its secret.</summary>
    /// <param name="apiKeyId">The ID of the key, not its secret.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The key.</returns>
    /// <exception cref="ArgumentException">
    /// The ID cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such key.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ApiKeyRead> GetAsync(
        string apiKeyId,
        CancellationToken cancellationToken = default
    ) => SendAsync(new Call(Routes.ApiKeys.Get, apiKeyId), cancellationToken);

    /// <summary>
    /// Reads the API key of an environment with its secret. The PDPs of the environment can use
    /// this key.
    /// </summary>
    /// <remarks>
    /// The client needs an API key with write or admin access to the environment. If the key of the
    /// environment itself has admin access, the client needs admin access too.
    /// </remarks>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">The key or ID of the environment.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The key.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such project or environment.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ApiKeyRead> GetEnvironmentKeyAsync(
        string project,
        string environment,
        CancellationToken cancellationToken = default
    ) =>
        SendAsync(
            new Call(Routes.ApiKeys.GetEnvironmentKey, project, environment),
            cancellationToken
        );

    /// <summary>
    /// Gives an API key a new secret. The old one stops working for every client and PDP that uses
    /// it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The request is sent once, whatever <see cref="PermitClientOptions.MaxRetries"/> says,
    /// because each rotation ends the secret of the one before.
    /// </para>
    /// <para>
    /// After a <see cref="PermitConnectionException"/>, a <see cref="PermitServerException"/> or a
    /// <see cref="PermitUnexpectedResponseException"/>, the key can have a new secret.
    /// <see cref="GetAsync"/> returns it.
    /// </para>
    /// <para>
    /// If this client uses the key itself, create a new client with the new secret. After a failure
    /// its old secret may no longer work, so read the new one with another API key.
    /// </para>
    /// </remarks>
    /// <param name="apiKeyId">The ID of the key, not its secret.</param>
    /// <param name="cancellationToken">
    /// Ends the call. The key can have a new secret then, as after a failure.
    /// </param>
    /// <returns>The key with its new secret.</returns>
    /// <exception cref="ArgumentException">
    /// The ID cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such key.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ApiKeyRead> RotateSecretAsync(
        string apiKeyId,
        CancellationToken cancellationToken = default
    ) => SendAsync(new Call(Routes.ApiKeys.RotateSecret, apiKeyId), cancellationToken);

    /// <summary>
    /// Deletes an API key, and the PDP configuration that the API created with it. Every client and
    /// PDP that uses the key loses its access.
    /// </summary>
    /// <param name="apiKeyId">The ID of the key, not its secret.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The ID cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The client may not delete the key, or it is the one that
    /// <see cref="GetEnvironmentKeyAsync"/> returns, which nobody can delete.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such key, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string apiKeyId,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.ApiKeys.Delete, apiKeyId), cancellationToken);

    private Task<ApiKeyRead> SendAsync(Call call, CancellationToken cancellationToken) =>
        caller.SendAsync(call, ApiKeyRead.ReadJson, cancellationToken);
}
