using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Permit Elements, the user interfaces that you embed in your application. Your server logs a user
/// in with <see cref="LoginAsUserAsync"/>.
/// </summary>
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

    private static void WriteLogin(JsonOutput json, (string User, string Tenant) login)
    {
        var fields = json.Object(nameof(LoginAsUserAsync));
        fields.Required("tenant_id", login.Tenant, JsonOutput.Text);
        fields.Required("user_id", login.User, JsonOutput.Text);
        fields.End();
    }
}
