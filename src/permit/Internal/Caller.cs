using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace PermitSDK.Internal;

/// <summary>
/// Sends the calls of a client and its services, and fills in the project and the environment.
/// </summary>
internal sealed class Caller : IDisposable
{
    /// <summary>The shortest time limit of the request for the scope of the API key.</summary>
    public static readonly TimeSpan ScopeLimit = TimeSpan.FromSeconds(30);

    /// <summary>For a test double, whose calls all fail unless it overrides the method.</summary>
    public static readonly Caller OfTestDouble = new();

    private readonly Transport? transport;
    private readonly ScopeSource? scope;
    private readonly Facts facts = Facts.ToApi;

    /// <summary>Creates the caller of a new client. This opens no connection.</summary>
    public Caller(ClientSettings settings, ILogger logger)
    {
        transport = new Transport(settings.Api, settings.Pdp, settings.Transport, logger);
        scope = settings.Scope is { } given
            ? new ScopeSource(given)
            : ScopeOfKey(transport, settings.Transport);
        facts = settings.Facts;
    }

    private Caller() { }

    private Caller(Transport transport, ScopeSource scope, Facts facts)
    {
        this.transport = transport;
        this.scope = scope;
        this.facts = facts;
    }

    /// <summary>Returns a caller for another scope, over the same connections.</summary>
    public Caller WithScope(Scope other) =>
        new(
            TransportFor("WithScope").Share(null),
            new ScopeSource(other),
            facts with
            {
                IsOtherScope = true,
            }
        );

    /// <summary>Returns a caller with another limit, over the same connections and scope.</summary>
    public Caller WithTimeout(TimeSpan limit) =>
        new(TransportFor("WithTimeout").Share(limit), scope!, facts);

    /// <summary>
    /// Returns a caller for the writes that the PDP can wait for, over the same connections. It
    /// refuses all other calls.
    /// </summary>
    /// <param name="timeout">The longest wait.</param>
    /// <param name="policy">What happens after it, or null for the policy of the client.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The wait or the policy is not valid.
    /// </exception>
    /// <exception cref="InvalidOperationException">Facts do not go through the PDP.</exception>
    public Caller WithWaitForSync(TimeSpan timeout, SyncPolicy? policy) =>
        new(TransportFor("WithWaitForSync"), scope!, facts.WithWait(timeout, policy));

    /// <summary>Returns the scope of the calls, and reads that of the API key if need be.</summary>
    public async Task<Scope> GetScopeAsync(CancellationToken cancellationToken)
    {
        var route = Routes.Client.GetScope;
        return await TransportFor(route.Operation)
            .WithinLimitAsync(route, scope!.GetAsync, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Sends a call. If its path starts with a project and an environment, they come from the scope
    /// of the client, and the call has only the keys after them.
    /// </summary>
    /// <exception cref="ArgumentException">A key is not safe to send.</exception>
    /// <exception cref="InvalidOperationException">
    /// The scope has no environment, or the PDP cannot do what the client asks for.
    /// </exception>
    public async Task<Reply> SendAsync(Call call, CancellationToken cancellationToken)
    {
        var sender = TransportFor(call.Route.Operation);
        call = facts.Prepare(call);
        var route = call.Route;
        if (!route.IsInScope)
        {
            return await sender.SendAsync(call, cancellationToken).ConfigureAwait(false);
        }
        CheckKeys(call);
        return await sender
            .SendAsync(
                route,
                async stop =>
                {
                    var known = await scope!.GetAsync(stop).ConfigureAwait(false);
                    var (project, environment) = known.Keys(route.Operation);
                    return call with { Keys = [project, environment, .. call.Keys] };
                },
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    /// <summary>Sends a call and reads its reply.</summary>
    public async Task<T> SendAsync<T>(
        Call call,
        JsonRead<T> read,
        CancellationToken cancellationToken
    )
    {
        var reply = await SendAsync(call, cancellationToken).ConfigureAwait(false);
        return reply.Read(read);
    }

    /// <summary>
    /// Returns a result that needs no request. It throws like any other call if the client is
    /// closed or the call is cancelled.
    /// </summary>
    public Task<T> AnswerAsync<T>(Route route, T result, CancellationToken cancellationToken) =>
        WithinLimitAsync(route, _ => Task.FromResult(result), cancellationToken);

    /// <summary>Does work that needs several requests within the time limit of one call.</summary>
    /// <param name="route">The operation, for the time limit and its exception.</param>
    /// <param name="work">Sends the requests. Its token ends when the call does.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    public async Task<T> WithinLimitAsync<T>(
        Route route,
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken
    ) =>
        await TransportFor(route.Operation)
            .WithinLimitAsync(route, work, cancellationToken)
            .ConfigureAwait(false);

    /// <summary>Reads one page of a list.</summary>
    /// <param name="call">The call. The page and the filters are added to its query.</param>
    /// <param name="options">The options of the customer.</param>
    /// <param name="read">Reads an item.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    public async Task<Page<T>> ListAsync<T>(
        Call call,
        ListOptions? options,
        JsonRead<T> read,
        CancellationToken cancellationToken
    )
    {
        var request = PageRequest.First(call, options);
        return (
            await ReadPageAsync(call, request, read, cancellationToken).ConfigureAwait(false)
        ).Page;
    }

    /// <summary>
    /// Returns the items of all pages. It checks the options and the keys at once, and only a loop
    /// over the items sends requests.
    /// </summary>
    /// <param name="call">The call. The page and the filters are added to its query.</param>
    /// <param name="options">The options of the customer.</param>
    /// <param name="read">Reads an item.</param>
    /// <param name="countsMissing">
    /// Whether the total count of the list has items that the API leaves out of its pages.
    /// </param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <param name="method">
    /// The method that a test double has to override. The compiler sets it. The route has the name
    /// of the method for one page.
    /// </param>
    public IAsyncEnumerable<T> ListAllAsync<T>(
        Call call,
        ListOptions? options,
        JsonRead<T> read,
        bool countsMissing = false,
        CancellationToken cancellationToken = default,
        [CallerMemberName] string method = ""
    )
    {
        var service = call.Route.Operation.Split('.')[..^1];
        _ = TransportFor(string.Join('.', [.. service, method]));
        CheckKeys(facts.Prepare(call));
        return Pages.ReadAll(
            PageRequest.First(call, options),
            (request, stop) => ReadPageAsync(call, request, read, stop),
            countsMissing,
            cancellationToken
        );
    }

    /// <summary>
    /// Ends the calls of this caller. Only that of the client closes connections.
    /// </summary>
    public void Dispose() => transport?.Dispose();

    /// <summary>
    /// Refuses a wrong key before anything is sent, such as the request for the scope.
    /// </summary>
    private static void CheckKeys(Call call)
    {
        const string Any = "-";
        call.Route.Path(call.Route.IsInScope ? [Any, Any, .. call.Keys] : call.Keys);
    }

    private async Task<PageReply<T>> ReadPageAsync<T>(
        Call call,
        PageRequest request,
        JsonRead<T> read,
        CancellationToken cancellationToken
    )
    {
        var page = call with { Query = request.ToQuery() };
        var reply = await SendAsync(page, cancellationToken).ConfigureAwait(false);
        return new PageReply<T>(reply.Read(json => Pages.Read(json, request, read)), reply.Body);
    }

    private Transport TransportFor(string operation) =>
        transport
        ?? throw new InvalidOperationException(
            $"{operation} has no result in this test double. Override the method."
        );

    /// <summary>
    /// Returns the source of the scope that the API key belongs to. Calls with different limits
    /// wait for the same request, so it has a limit of its own.
    /// </summary>
    private static ScopeSource ScopeOfKey(Transport transport, TransportSettings settings)
    {
        var limit = settings.ApiLimit > ScopeLimit ? settings.ApiLimit : ScopeLimit;
#pragma warning disable CA2000 // Disposing the transport of the client ends this view too.
        var sender = transport.Share(limit);
#pragma warning restore CA2000
        return new ScopeSource(
            async () =>
            {
                var call = new Call(Routes.Client.GetScope);
                var reply = await sender
                    .SendAsync(call, CancellationToken.None)
                    .ConfigureAwait(false);
                return reply.Read(ReadScope);
            },
            settings.Time
        );
    }

    private static Scope ReadScope(JsonInput json)
    {
        var key = json.Object("APIKeyScopeRead");
        key.Required("organization_id", JsonInput.Text);
        return new Scope
        {
            Project = key.Optional("project_id", JsonInput.Text),
            Environment = key.Optional("environment_id", JsonInput.Text),
        };
    }
}
