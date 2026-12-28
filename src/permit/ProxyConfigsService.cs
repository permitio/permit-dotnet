using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The proxy configs of an environment. A proxy config has the credential that the Permit proxy
/// adds to the requests it sends on to a backend service, and the rules that map a request to a
/// resource and an action.
/// </summary>
/// <remarks>
/// The credential is a <see cref="ProxyConfigSecret"/>. It is hidden in a text and in JSON.
/// <see cref="ProxyConfigSecret.RevealText"/> returns a token, or a user name and a password, and
/// <see cref="ProxyConfigSecret.RevealHeaders"/> returns headers. If the API key of the client
/// cannot change proxy configs, the API gives the text <c>********</c> in place of every
/// credential.
/// </remarks>
/// <example>
/// <code>
/// var token = Environment.GetEnvironmentVariable("REPORTS_TOKEN")!;
/// await permit.ProxyConfigs.CreateAsync(
///     new ProxyConfigCreate
///     {
///         Key = "reports",
///         Name = "Reports",
///         AuthMechanism = AuthMechanism.Bearer,
///         Secret = ProxyConfigSecret.Bearer(token),
///         MappingRules =
///         [
///             new MappingRule
///             {
///                 HttpMethod = MappingRuleHttpMethod.Get,
///                 Url = "https://reports.example.com/documents",
///                 Resource = "document",
///                 Action = "read",
///             },
///         ],
///     }
/// );
/// </code>
/// </example>
public class ProxyConfigsService
{
    private readonly Caller caller;

    internal ProxyConfigsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ProxyConfigsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the proxy configs.</summary>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ProxyConfigRead>> ListAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ProxyConfigs.List),
            options,
            ProxyConfigRead.ReadJson,
            cancellationToken
        );

    /// <summary>Returns all proxy configs. Only a loop over them sends requests.</summary>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The proxy configs.</returns>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ProxyConfigRead> ListAllAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ProxyConfigs.List),
            options,
            ProxyConfigRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates a proxy config. The secret also gives it the auth mechanism.</summary>
    /// <remarks>
    /// <para>
    /// The API also creates the resources, actions and attributes that the mapping rules name and
    /// the environment does not have. <see cref="UpdateAsync"/> does not.
    /// </para>
    /// <para>
    /// For a proxy config without a credential, set the secret to null and
    /// <see cref="ProxyConfigCreate.ClearAuthMechanism"/> to true.
    /// </para>
    /// </remarks>
    /// <param name="proxyConfig">The proxy config to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The proxy config that was created.</returns>
    /// <exception cref="ArgumentException">
    /// The secret does not fit the auth mechanism. Or it is a text with a colon that was read from
    /// a proxy config, and the auth mechanism is not set.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// There is already a proxy config with this key, or a published condition set uses an
    /// attribute that the mapping rules create, and could not take its type.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key may not do this, or a policy guard protects the environment.
    /// </exception>
    /// <exception cref="PermitValidationException">The API does not accept a value.</exception>
    /// <exception cref="PermitApiException">
    /// The call failed, for example with status 400 because a mapping rule has no valid URL or
    /// regular expression.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ProxyConfigRead> CreateAsync(
        ProxyConfigCreate proxyConfig,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.ProxyConfigs.Create).WithBody(
            proxyConfig,
            ProxyConfigCreate.WriteJson
        );
        // Without an auth mechanism, the API takes each text for a bearer token.
        if (proxyConfig.AuthMechanism is null && proxyConfig.Secret?.CanBeBasic == true)
        {
            throw new ArgumentException(
                "The secret was read from a proxy config. It can be a token, or a user name and a "
                    + "password. Also set the auth mechanism of that proxy config.",
                nameof(proxyConfig)
            );
        }
        return SendAsync(call, proxyConfig.Secret, cancellationToken);
    }

    /// <summary>Reads a proxy config.</summary>
    /// <param name="proxyConfig">The key or ID of the proxy config.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The proxy config.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such proxy config.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ProxyConfigRead> GetAsync(
        string proxyConfig,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ProxyConfigs.Get, proxyConfig),
            ProxyConfigRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes a proxy config. Properties that are null in the update stay as they are.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A new secret also changes the auth mechanism to its own. With one that was read from another
    /// proxy config, also set the <see cref="ProxyConfigUpdate.AuthMechanism"/> that was read. To
    /// remove the credential, set both <see cref="ProxyConfigUpdate.ClearSecret"/> and
    /// <see cref="ProxyConfigUpdate.ClearAuthMechanism"/> to true.
    /// </para>
    /// <para>
    /// A mapping rule replaces the rule with the same URL and HTTP method, or is added if there is
    /// none. With <see cref="MappingRuleUpdate.ShouldDelete"/> it removes that rule. The proxy
    /// config keeps its other rules. If it has several rules with the same URL and HTTP method,
    /// such as for different headers, an update with any mapping rule keeps only the last of them.
    /// </para>
    /// <para>
    /// Unlike <see cref="CreateAsync"/>, this does not check the URL or the regular expression of a
    /// mapping rule. Check it before you send it.
    /// </para>
    /// </remarks>
    /// <param name="proxyConfig">The key or ID of the proxy config.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The proxy config after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash. Or
    /// the secret does not fit the auth mechanism.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such proxy config.</exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key may not do this, or a policy guard protects the environment.
    /// </exception>
    /// <exception cref="PermitValidationException">The API does not accept a value.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ProxyConfigRead> UpdateAsync(
        string proxyConfig,
        ProxyConfigUpdate update,
        CancellationToken cancellationToken = default
    )
    {
        var call = new Call(Routes.ProxyConfigs.Update, proxyConfig).WithBody(
            update,
            ProxyConfigUpdate.WriteJson
        );
        return SendAsync(call, update.Secret, cancellationToken);
    }

    /// <summary>Deletes a proxy config.</summary>
    /// <param name="proxyConfig">The key or ID of the proxy config.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such proxy config, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitForbiddenException">
    /// The API key may not do this, or a policy guard protects the environment.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string proxyConfig,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.ProxyConfigs.Delete, proxyConfig), cancellationToken);

    /// <summary>
    /// Sends a proxy config. The URL and the headers of its rules can hold a credential too.
    /// </summary>
    private Task<ProxyConfigRead> SendAsync(
        Call call,
        ProxyConfigSecret? secret,
        CancellationToken cancellationToken
    ) =>
        caller.SendAsync(
            call.WithPossibleSecrets() with
            {
                Secrets = [.. secret?.Credentials() ?? []],
            },
            ProxyConfigRead.ReadJson,
            cancellationToken
        );
}
