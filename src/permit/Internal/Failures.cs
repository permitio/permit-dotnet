using System.Globalization;
using System.Net;

namespace PermitSDK.Internal;

/// <summary>Creates the exceptions for failed calls to an endpoint, without credentials.</summary>
internal sealed class Failures
{
    private const int MaxListedErrors = 10;
    private const string Split = "Split it into several calls.";

    private readonly Endpoint endpoint;
    private readonly Redactor redactor;
    private readonly string server;

    public Failures(Endpoint endpoint)
        : this(endpoint, endpoint.Redactor) { }

    private Failures(Endpoint endpoint, Redactor redactor)
    {
        this.endpoint = endpoint;
        this.redactor = redactor;
        server = (endpoint.IsPdp ? "the PDP at " : "the Permit API at ") + endpoint.Server;
    }

    /// <summary>Returns failures that also leave out the credentials of one call.</summary>
    public Failures Without(IReadOnlyList<string> secrets) =>
        secrets.Count == 0 ? this : new Failures(endpoint, redactor.With(secrets));

    /// <summary>Returns the exception for a reply whose status is not in 200 to 299.</summary>
    /// <param name="route">The operation.</param>
    /// <param name="statusCode">The HTTP status.</param>
    /// <param name="body">The body of the reply.</param>
    /// <param name="requestId">The X-Request-ID header.</param>
    /// <param name="retryAfter">The wait that the server asks for.</param>
    /// <param name="hasLostBody">Whether the reply had a body that could not be read.</param>
    public PermitApiException ErrorReply(
        Route route,
        int statusCode,
        ReadOnlySpan<byte> body,
        string? requestId,
        TimeSpan? retryAfter,
        bool hasLostBody = false
    )
    {
        var error = ErrorBody.Parse(body);
        PermitFieldError[] errors =
        [
            .. error.Errors.Select(field => new PermitFieldError(
                redactor.Clean(field.Location),
                redactor.Clean(field.Message)
            )
            {
                Type = Clean(field.Type),
            }),
        ];
        var hasNoBody = !hasLostBody && body.Trim(" \t\r\n"u8).IsEmpty;
        var hint = statusCode switch
        {
            413 => $"The request is too long. {Split}",
            _ when endpoint.IsPdp => PdpHint(route, statusCode, hasNoBody),
            _ => ApiHint(statusCode, error),
        };
        if (hasLostBody)
        {
            hint = $"The body of the reply could not be read. {hint}".TrimEnd();
        }
        var reply = new ErrorReply(
            route.Operation,
            statusCode,
            Clean(error.Code),
            DetailOf(error, errors),
            Clean(error.Id) ?? Clean(requestId),
            Array.AsReadOnly(errors),
            error.AdditionalInfo is { } info ? redactor.Clean(info) : null,
            hint
        );
        return statusCode switch
        {
            401 => new PermitUnauthorizedException(reply),
            403 => new PermitForbiddenException(reply),
            404 => new PermitNotFoundException(reply),
            409 => new PermitConflictException(reply),
            422 => new PermitValidationException(reply),
            429 => new PermitRateLimitedException(reply) { RetryAfter = retryAfter },
            >= 500 and <= 599 => new PermitServerException(reply),
            _ => new PermitApiException(reply),
        };
    }

    /// <summary>
    /// Returns the exception for a success status with content that the SDK cannot use.
    /// </summary>
    /// <param name="route">The operation.</param>
    /// <param name="statusCode">The HTTP status.</param>
    /// <param name="requestId">The X-Request-ID header.</param>
    /// <param name="problem">What is wrong. It can name a field of the reply.</param>
    public PermitUnexpectedResponseException UnexpectedReply(
        Route route,
        int statusCode,
        string? requestId,
        string problem
    ) =>
        new(
            route.Operation,
            $"unexpected reply with status {statusCode} from {server}: {redactor.Clean(problem)}",
            statusCode
        )
        {
            RequestId = Clean(requestId),
        };

    /// <summary>Returns whether a proxy refused a request because it wants a password.</summary>
    public static bool IsProxyLogin(Exception failure) =>
        failure is HttpRequestException { StatusCode: HttpStatusCode.ProxyAuthenticationRequired };

    /// <summary>Returns the exception for a request that got no complete reply.</summary>
    /// <param name="route">The operation.</param>
    /// <param name="failure">What .NET threw.</param>
    /// <param name="isOverPdpLimit">Whether the PDP refuses a request of this length.</param>
    public PermitConnectionException NoReply(
        Route route,
        Exception failure,
        bool isOverPdpLimit = false
    )
    {
        if (IsProxyLogin(failure))
        {
            return new PermitConnectionException(
                route.Operation,
                $"no reply from {server}. The proxy asked for a user name and a password"
                    + " (status 407).",
                null
            );
        }
        var reason = Describe(failure);
        var cause = failure.GetBaseException();
        // The first text alone, such as "An error occurred while sending the request.", often gives
        // no reason, and many logs keep nothing else.
        if (!failure.Message.Contains(cause.Message, StringComparison.Ordinal))
        {
            reason += $" {Describe(cause)}";
        }
        var advice = isOverPdpLimit
            ? $"The PDP refuses a request of more than 2 MB. {Split}"
            : WhatToCheck();
        return new PermitConnectionException(
            route.Operation,
            $"no reply from {server} ({reason}). {advice}",
            redactor.IsSafe(failure) ? failure : null
        );
    }

    /// <summary>Returns the exception for a call that did not finish in time.</summary>
    public PermitTimeoutException Timeout(Route route, TimeSpan limit)
    {
        var milliseconds = limit.TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture);
        return new PermitTimeoutException(
            route.Operation,
            $"no complete reply from {server} within {milliseconds} ms. {WhatToCheck()}"
        );
    }

    private string? PdpHint(Route route, int statusCode, bool hasNoBody) =>
        statusCode switch
        {
            // Permit runs the cloud PDP, so only the key of the client can be wrong there.
            401 or 403 when endpoint.IsCloudPdp => "Check the API key.",
            401 or 403 => "Check that the PDP runs with the same API key as this client.",
            // The cloud PDP gives no body for a route that it does not serve. With a body, the
            // object does not exist.
            404 when hasNoBody => ContainerHint(route),
            405 or 501 => ContainerHint(route),
            424 => "Permit made the change, and it did not reach the PDP within the wait.",
            _ => null,
        };

    private static string? ContainerHint(Route route)
    {
        if (!route.IsContainerOnly)
        {
            return null;
        }
        const string Hint = "Only the PDP container serves this call. The cloud PDP does not.";
        return route.Operation == Routes.Client.CheckInAllTenants.Operation
            ? Hint
                + " There, GetUserPermissionsAsync without tenants returns the permissions of the"
                + " user in every tenant."
            : Hint;
    }

    private static string? ApiHint(int statusCode, ErrorBody error) =>
        statusCode == 404 && error is { Message: "Not Found", Code: null, Id: null }
            ? "If the object exists, check the API address: the API answers an unknown path like"
                + " this too."
            : null;

    private string WhatToCheck()
    {
        if (!endpoint.IsPdp)
        {
            return "Check the API address, and that this machine can reach it.";
        }
        if (endpoint.IsCloudPdp)
        {
            return "Check the PDP address, and that this machine can reach it.";
        }
        var check = "Check that the PDP is running, and that the PDP address is right.";
        return endpoint.IsLoopback
            ? check + " Inside a container, localhost is that container and not its host."
            : check;
    }

    private string? DetailOf(ErrorBody error, PermitFieldError[] errors)
    {
        var listed = string.Join("; ", errors.Take(MaxListedErrors).Select(field => $"{field}"));
        var more = errors.Length - MaxListedErrors;
        listed += more > 0 ? $"; and {more} more" : "";
        // Each part is clean by itself. In "header.authorization: Field required", the reason would
        // look like a credential.
        var detail = Redactor.Shorten($"{Clean(error.Message)} {listed}".Trim());
        return detail.Length == 0 ? Clean(error.Title) : detail;
    }

    private string Describe(Exception failure) =>
        $"{failure.GetType().Name}: {redactor.Clean(failure.Message)}";

    private string? Clean(string? text)
    {
        var cleaned = text is null ? "" : redactor.Clean(text);
        return cleaned.Length == 0 ? null : cleaned;
    }
}
