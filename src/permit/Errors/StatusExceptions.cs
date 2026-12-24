using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>The API key is missing, wrong or no longer valid (status 401).</summary>
public sealed class PermitUnauthorizedException : PermitApiException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed.</param>
    public PermitUnauthorizedException(string operation)
        : base(operation, 401) { }

    internal PermitUnauthorizedException(ErrorReply reply)
        : base(reply) { }
}

/// <summary>The API key does not allow this call (status 403).</summary>
public sealed class PermitForbiddenException : PermitApiException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed.</param>
    public PermitForbiddenException(string operation)
        : base(operation, 403) { }

    internal PermitForbiddenException(ErrorReply reply)
        : base(reply) { }
}

/// <summary>The object does not exist (status 404).</summary>
public sealed class PermitNotFoundException : PermitApiException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed.</param>
    public PermitNotFoundException(string operation)
        : base(operation, 404) { }

    internal PermitNotFoundException(ErrorReply reply)
        : base(reply) { }
}

/// <summary>The object already exists, or another object stands in the way (status 409).</summary>
public sealed class PermitConflictException : PermitApiException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed.</param>
    public PermitConflictException(string operation)
        : base(operation, 409) { }

    internal PermitConflictException(ErrorReply reply)
        : base(reply) { }
}

/// <summary>The API or the PDP did not accept a value in the request (status 422).</summary>
public sealed class PermitValidationException : PermitApiException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed.</param>
    public PermitValidationException(string operation)
        : base(operation, 422) { }

    internal PermitValidationException(ErrorReply reply)
        : base(reply) => Errors = reply.Errors;

    /// <summary>The fields that failed. Empty if the reply does not list them.</summary>
    public IReadOnlyList<PermitFieldError> Errors { get; init; } = [];
}

/// <summary>The API or the PDP got too many requests (status 429).</summary>
public sealed class PermitRateLimitedException : PermitApiException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed.</param>
    public PermitRateLimitedException(string operation)
        : base(operation, 429) { }

    internal PermitRateLimitedException(ErrorReply reply)
        : base(reply) { }

    /// <summary>How long the server asks to wait before the next request, if it says so.</summary>
    public TimeSpan? RetryAfter { get; init; }
}

/// <summary>The API or the PDP failed (status 500 to 599).</summary>
public sealed class PermitServerException : PermitApiException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed.</param>
    /// <param name="statusCode">The HTTP status.</param>
    public PermitServerException(string operation, int statusCode = 500)
        : base(operation, statusCode) { }

    internal PermitServerException(ErrorReply reply)
        : base(reply) { }
}
