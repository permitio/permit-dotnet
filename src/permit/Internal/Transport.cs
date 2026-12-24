using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;

namespace PermitSDK.Internal;

/// <summary>
/// Sends calls to the API and the PDP. It alone decides about time limits, repeated requests and
/// redirects, and not the handler of .NET below it.
/// </summary>
internal sealed partial class Transport : IDisposable
{
    private const int MaxBody = 64 << 20;
    private const int MaxErrorBody = 1 << 20;
    private const int MaxQuestion = 2 << 20;

    private static readonly TimeSpan FirstWait = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan LongestRetryAfter = TimeSpan.FromSeconds(60);

    private readonly Server api;
    private readonly Server pdp;
    private readonly TransportSettings settings;
    private readonly ILogger logger;
    private readonly bool ownsConnections;
    private readonly CancellationTokenSource disposing = new();

    // Its own token, and for a view also those of the transports that it comes from.
    private readonly CancellationToken[] disposed;
    private bool isDisposed;

    /// <summary>Creates a transport. This opens no connection.</summary>
    /// <param name="api">The Permit API.</param>
    /// <param name="pdp">The PDP.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="logger">Gets one line for each attempt.</param>
    public Transport(Endpoint api, Endpoint pdp, TransportSettings settings, ILogger logger)
    {
        this.api = new Server(api, settings.ConfigureHandler);
        this.pdp = new Server(pdp, settings.ConfigureHandler);
        this.settings = settings;
        this.logger = logger;
        ownsConnections = true;
        disposed = [disposing.Token];
    }

    private Transport(Transport origin, TransportSettings settings)
    {
        api = origin.api;
        pdp = origin.pdp;
        this.settings = settings;
        logger = origin.logger;
        disposed = [.. origin.disposed, disposing.Token];
    }

    /// <summary>
    /// Returns a view: a transport over the same connections. Disposing it ends only its own calls,
    /// and disposing this one ends those of the view too. This one does not keep the view alive.
    /// </summary>
    /// <param name="limit">The time for a call to either server, or null for no change.</param>
    public Transport Share(TimeSpan? limit) =>
        new(
            this,
            limit is { } time ? settings with { ApiLimit = time, PdpLimit = time } : settings
        );

    /// <summary>Sends a call to the server of its route, and again as its rule allows.</summary>
    /// <exception cref="ArgumentException">A key is not safe to send.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    /// <exception cref="OperationCanceledException">The caller cancelled the call.</exception>
    /// <exception cref="ObjectDisposedException">The client is disposed.</exception>
    public Task<Reply> SendAsync(Call call, CancellationToken cancellationToken) =>
        SendAsync(call.Route, _ => ValueTask.FromResult(call), cancellationToken);

    /// <summary>Prepares a call and sends it, both within its time limit.</summary>
    /// <param name="route">The operation, for the time limit and its exception.</param>
    /// <param name="prepare">
    /// Returns the call. It runs once, and its token ends with the time limit, with the caller's
    /// token and with the client. Its own exceptions pass through.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    public async Task<Reply> SendAsync(
        Route route,
        Func<CancellationToken, ValueTask<Call>> prepare,
        CancellationToken cancellationToken
    )
    {
        ThrowIfStopped(cancellationToken);
        var limit = LimitOf(route);
        var start = settings.Time.GetTimestamp();
        using var timer = new CancellationTokenSource(limit, settings.Time);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource([
            cancellationToken,
            timer.Token,
            .. disposed,
        ]);
        try
        {
            var call = await prepare(stop.Token).ConfigureAwait(false);
            if (call.ServerWait > TimeSpan.Zero)
            {
                limit += call.ServerWait;
                var left = limit - settings.Time.GetElapsedTime(start);
                timer.CancelAfter(left > TimeSpan.Zero ? left : TimeSpan.Zero);
            }
            return await SendAsync(call, start, limit, stop.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            ThrowIfStopped(cancellationToken);
            throw ServerOf(route).Failures.Timeout(route, limit);
        }
    }

    /// <summary>
    /// Waits for work that several calls share, as long as a call of a route can take.
    /// </summary>
    /// <param name="route">The operation, for the time limit and its exception.</param>
    /// <param name="wait">
    /// Returns the result. Its token ends with the time limit, with the caller's token and with the
    /// client. Its own exceptions pass through.
    /// </param>
    /// <param name="cancellationToken">Ends the wait.</param>
    public async Task<T> WithinLimitAsync<T>(
        Route route,
        Func<CancellationToken, Task<T>> wait,
        CancellationToken cancellationToken
    )
    {
        ThrowIfStopped(cancellationToken);
        var limit = LimitOf(route);
        using var timer = new CancellationTokenSource(limit, settings.Time);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource([
            cancellationToken,
            timer.Token,
            .. disposed,
        ]);
        try
        {
            return await wait(stop.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            ThrowIfStopped(cancellationToken);
            throw ServerOf(route).Failures.Timeout(route, limit);
        }
    }

    /// <summary>Ends the calls in progress. Only a view leaves the connections open.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref isDisposed, true))
        {
            return;
        }
        disposing.Cancel();
        disposing.Dispose();
        if (ownsConnections)
        {
            api.Dispose();
            pdp.Dispose();
        }
    }

    private TimeSpan LimitOf(Route route) =>
        route.IsDoneByApi ? settings.ApiLimit : settings.PdpLimit;

    private Server ServerOf(Route route) => route.Target == Target.Pdp ? pdp : api;

    private void ThrowIfStopped(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ObjectDisposedException.ThrowIf(
            Array.Exists(disposed, token => token.IsCancellationRequested),
            typeof(Permit)
        );
    }

    private async Task<Reply> SendAsync(
        Call call,
        long start,
        TimeSpan limit,
        CancellationToken stop
    )
    {
        var server = ServerOf(call.Route);
        var rule = call.Route.Retry;
        // Whether the server may have acted on an earlier attempt.
        var unclear = false;
        for (var attempt = 1; ; attempt++)
        {
            var (answer, failure) = await TryAsync(call, server, attempt, stop)
                .ConfigureAwait(false);
            var canRepeat = answer is null
                ? rule.CoversLostReply() && !IsFinal(failure!)
                : rule.CoversStatus(answer.StatusCode, unclear);
            var wait = canRepeat ? WaitAfter(attempt, answer?.RetryAfter) : null;
            if (wait is null || wait >= limit - settings.Time.GetElapsedTime(start))
            {
                return answer is null
                    ? throw server
                        .Failures.Without(call.Hidden())
                        .NoReply(call.Route, failure!, IsOverPdpLimit(call, failure!))
                    : ReplyTo(call, server, answer, unclear);
            }
            unclear |= answer is null
                ? MayHaveArrived(failure!)
                : RetryRules.IsServerError(answer.StatusCode);
            await Task.Delay(wait.Value, settings.Time, stop).ConfigureAwait(false);
        }
    }

    /// <summary>Returns the answer to one attempt, or why there is none.</summary>
    private async Task<(Answer? Answer, Exception? Failure)> TryAsync(
        Call call,
        Server server,
        int attempt,
        CancellationToken stop
    )
    {
        var start = settings.Time.GetTimestamp();
        using var request = RequestFor(call, server.Endpoint);
        var (answer, failure) = await ExchangeAsync(server, request, stop).ConfigureAwait(false);
        var time = MillisecondsSince(start);
        if (answer is not null)
        {
            LogAnswer(call.Route.Operation, call.Route.Target, answer.StatusCode, attempt, time);
            return (answer, null);
        }
        if (
            !stop.IsCancellationRequested
            && failure is OperationCanceledException { InnerException: { } cause }
        )
        {
            // The handler reports a connection that did not open in time as a cancelled task. When
            // the call itself ends, the cause is only the connection that .NET closes for that.
            failure = cause;
        }
        var kind = failure!.GetType().Name;
        if (failure is HttpRequestException { HttpRequestError: var error })
        {
            kind += $" {error}";
        }
        LogNoAnswer(call.Route.Operation, call.Route.Target, kind, attempt, time);
        stop.ThrowIfCancellationRequested();
        return (null, failure);
    }

    private async Task<(Answer? Answer, Exception? Failure)> ExchangeAsync(
        Server server,
        HttpRequestMessage request,
        CancellationToken stop
    )
    {
        var (response, failure) = await CatchAsync(() => server.Client.SendAsync(request, stop))
            .ConfigureAwait(false);
        if (response is null)
        {
            return (null, failure);
        }
        using var _ = response;
        if (response.StatusCode == HttpStatusCode.ProxyAuthenticationRequired)
        {
            // Only a proxy sends this status. For https the handler throws the same exception.
            var refusal = new HttpRequestException(
                HttpRequestError.ProxyTunnelError,
                statusCode: response.StatusCode
            );
            return (null, refusal);
        }
        (var body, failure) = await CatchAsync(() => ReadBodyAsync(response, stop))
            .ConfigureAwait(false);
        var isTooLong =
            failure is HttpRequestException
            {
                HttpRequestError: HttpRequestError.ConfigurationLimitExceeded,
            };
        // The status of an error alone still says what failed, and whether the server did the work.
        var isLost = response.IsSuccessStatusCode || stop.IsCancellationRequested;
        if (failure is not null && !isTooLong && isLost)
        {
            return (null, failure);
        }
        var answer = new Answer(
            (int)response.StatusCode,
            body ?? [],
            HasLostBody: body is null,
            isTooLong,
            response.Headers.TryGetValues("X-Request-ID", out var ids) ? ids.First() : null,
            RetryAfterIn(response.Headers)
        );
        return (answer, null);
    }

    private static async Task<byte[]> ReadBodyAsync(
        HttpResponseMessage response,
        CancellationToken stop
    )
    {
        var limit = response.IsSuccessStatusCode ? MaxBody : MaxErrorBody;
        try
        {
            await response.Content.LoadIntoBufferAsync(limit, stop).ConfigureAwait(false);
        }
        catch (InvalidOperationException e)
        {
            // .NET throws this for a broken body in Brotli, and an InvalidDataException for the
            // other formats.
            throw new InvalidDataException(e.Message, e);
        }
        return await response.Content.ReadAsByteArrayAsync(stop).ConfigureAwait(false);
    }

    /// <summary>
    /// Returns the result of a call into .NET, or its exception. Its types are not only those of a
    /// lost connection: a body that cannot be decompressed and a proxy that .NET does not support
    /// have others, and code of the application in the handler can throw any.
    /// </summary>
    private static async Task<(T? Result, Exception? Failure)> CatchAsync<T>(Func<Task<T>> call)
        where T : class
    {
        try
        {
            return (await call().ConfigureAwait(false), null);
        }
#pragma warning disable CA1031 // The caller gets the exception, as a PermitException.
        catch (Exception e)
#pragma warning restore CA1031
        {
            return (null, e);
        }
    }

    private static HttpRequestMessage RequestFor(Call call, Endpoint endpoint)
    {
        var request = endpoint.Request(call.Route, call.Query, call.Keys);
        SdkHeaders.AddTo(request.Headers);
        request.Headers.Add("Accept", "application/json");
        foreach (var (name, value) in call.Headers)
        {
            request.Headers.Add(name, value);
        }
        if (call.Token is { } token)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Reveal());
        }
        if (call.Body is not null)
        {
            request.Content = new ByteArrayContent(call.Body);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }
        else if (request.Method != HttpMethod.Get)
        {
            // The handler sends a request without a content object up to three times more when the
            // connection ends without a reply. That is always harmless only for a GET.
            request.Content = new ByteArrayContent([]);
        }
        return request;
    }

    private static Reply ReplyTo(Call call, Server server, Answer answer, bool unclear)
    {
        if (answer.IsSuccess && ProblemOf(call.Route, answer) is { } problem)
        {
            throw server.Failures.UnexpectedReply(
                call.Route,
                answer.StatusCode,
                answer.RequestId,
                problem
            );
        }
        if (answer.IsSuccess || (unclear && IsMissingObject(call, answer)))
        {
            return new Reply(call, answer, server.Failures);
        }
        throw server
            .Failures.Without(call.Hidden())
            .ErrorReply(
                call.Route,
                answer.StatusCode,
                answer.Body,
                answer.RequestId,
                answer.RetryAfter,
                answer.HasLostBody
            );
    }

    /// <summary>
    /// Returns why a reply with a success status is not the expected one, or null if it is. The
    /// API and the writes of facts have several of these statuses. A question to the PDP has one.
    /// </summary>
    private static string? ProblemOf(Route route, Answer answer)
    {
        if (!route.IsDoneByApi && answer.StatusCode != 200)
        {
            return "only status 200 answers a question to the PDP";
        }
        return answer.IsTooLong ? $"the body is longer than {MaxBody} bytes" : null;
    }

    /// <summary>
    /// Returns whether the API did not find the object of a DELETE. Without a body, the path names
    /// all that can be missing. A gateway can answer 404 too, but without a code of the API, which
    /// gives none for a user that is not in the tenant.
    /// </summary>
    private static bool IsMissingObject(Call call, Answer answer)
    {
        if (
            answer.StatusCode != 404
            || call.Route.Method != HttpMethod.Delete
            || call.Body is not null
        )
        {
            return false;
        }
        var error = ErrorBody.Parse(answer.Body);
        return error.Code is null
            ? error.Message?.StartsWith(
                "No such user found under tenant ",
                StringComparison.Ordinal
            ) == true
            : error.Code == "NOT_FOUND";
    }

    /// <summary>Returns the wait before the next attempt, or null if there is none.</summary>
    private TimeSpan? WaitAfter(int attempt, TimeSpan? retryAfter)
    {
        if (attempt > settings.MaxRetries)
        {
            return null;
        }
        if (retryAfter is not null)
        {
            return retryAfter <= LongestRetryAfter ? retryAfter : null;
        }
        const int LastDoubling = 5;
        var longest = FirstWait * (1 << Math.Min(attempt - 1, LastDoubling));
        return settings.Jitter(longest < LongestWait ? longest : LongestWait);
    }

    private TimeSpan? RetryAfterIn(HttpResponseHeaders headers)
    {
        if (headers.RetryAfter?.Date is not { } date)
        {
            return headers.RetryAfter?.Delta;
        }
        var wait = date - settings.Time.GetUtcNow();
        return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
    }

    /// <summary>
    /// Returns whether a failure ends the call. Only a lost connection or reply is worth another
    /// attempt. Any other exception comes from a setting, or from code of the application in the
    /// handler, and then the server may not have got the request.
    /// </summary>
    private static bool IsFinal(Exception failure) =>
        Failures.IsProxyLogin(failure)
        || failure
            is not (
                HttpRequestException
                or IOException
                or SocketException
                or TimeoutException
                or OperationCanceledException
                or InvalidDataException
            );

    /// <summary>
    /// Returns whether the server may have got a request without a reply. The handler throws a
    /// SocketException itself only for a connection that the server resets as soon as it is open.
    /// It throws an IOException itself, and a failed login without a status, only after the request
    /// was refused for want of a login. A failed login with a status follows a reply to the
    /// request. Code of the application can throw all of them too, and a cancellation.
    /// </summary>
    private static bool MayHaveArrived(Exception failure) =>
        failure
            is not (
                TimeoutException
                or SocketException
                or IOException
                or OperationCanceledException
                or HttpRequestException
                {
                    HttpRequestError: HttpRequestError.NameResolutionError
                        or HttpRequestError.ConnectionError
                        or HttpRequestError.SecureConnectionError
                        or HttpRequestError.ProxyTunnelError,
                }
                or HttpRequestException
                {
                    HttpRequestError: HttpRequestError.UserAuthenticationError,
                    StatusCode: null,
                }
            );

    /// <summary>
    /// Returns whether the PDP refused a question because of its length. It closes the connection
    /// then, often before the client can read its status 413. It passes the writes of facts on to
    /// the API, whatever their length.
    /// </summary>
    private static bool IsOverPdpLimit(Call call, Exception failure) =>
        call.Body?.Length > MaxQuestion && !call.Route.IsDoneByApi && MayHaveArrived(failure);

    private long MillisecondsSince(long start) =>
        (long)settings.Time.GetElapsedTime(start).TotalMilliseconds;

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "{Operation} to the {Server}: status {Status}, attempt {Attempt}, "
            + "{Milliseconds} ms"
    )]
    private partial void LogAnswer(
        string operation,
        Target server,
        int status,
        int attempt,
        long milliseconds
    );

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "{Operation} to the {Server}: {Failure}, attempt {Attempt}, {Milliseconds} ms"
    )]
    private partial void LogNoAnswer(
        string operation,
        Target server,
        string failure,
        int attempt,
        long milliseconds
    );

    /// <summary>The connections to one server.</summary>
    private sealed class Server : IDisposable
    {
        [SuppressMessage("Reliability", "CA2000", Justification = "The client owns its handler.")]
        public Server(Endpoint endpoint, Action<SocketsHttpHandler>? configure)
        {
            Endpoint = endpoint;
            Failures = new Failures(endpoint);
            Client = new HttpMessageInvoker(HandlerFor(endpoint, configure));
        }

        public Endpoint Endpoint { get; }

        public Failures Failures { get; }

        public HttpMessageInvoker Client { get; }

        public void Dispose() => Client.Dispose();

        private static SocketsHttpHandler HandlerFor(
            Endpoint endpoint,
            Action<SocketsHttpHandler>? configure
        )
        {
            var handler = new SocketsHttpHandler
            {
                ConnectTimeout = TimeSpan.FromSeconds(10),
                // A name is looked up only for a new connection.
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                // Many servers and load balancers close an idle connection after a minute. A create
                // that is sent at that moment is lost.
                PooledConnectionIdleTimeout = TimeSpan.FromSeconds(30),
                // .NET sends requests to this machine through the proxy of the environment too.
                UseProxy = !endpoint.IsLoopback,
            };
            configure?.Invoke(handler);
            handler.AllowAutoRedirect = false;
            handler.UseCookies = false;
            // With credentials, the handler answers a 401 with a second request.
            handler.Credentials = null;
            return handler;
        }
    }
}
