namespace PermitSDK;

/// <summary>
/// A reply that reports success but is not the expected one. Its content is wrong, such as a
/// decision that is missing, or a question to the PDP has another status than 200.
/// </summary>
public sealed class PermitUnexpectedResponseException : PermitException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed.</param>
    /// <param name="message">What is wrong with the reply.</param>
    /// <param name="statusCode">The HTTP status.</param>
    public PermitUnexpectedResponseException(string operation, string message, int statusCode)
        : base(operation, message, null) => StatusCode = statusCode;

    /// <summary>The HTTP status, such as 200.</summary>
    public int StatusCode { get; }

    /// <summary>The ID that Permit support can find the request by, if the reply has one.</summary>
    public string? RequestId { get; init; }
}
