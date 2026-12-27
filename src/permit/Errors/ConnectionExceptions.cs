namespace PermitSDK;

/// <summary>
/// The Permit API or the PDP gave no complete reply. The message names the address and what to
/// check. The server may still have carried out the request.
/// </summary>
public class PermitConnectionException : PermitException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed.</param>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">The cause.</param>
    public PermitConnectionException(
        string operation,
        string message,
        Exception? innerException = null
    )
        : base(operation, message, innerException) { }
}

/// <summary>The call did not finish within its time limit.</summary>
public sealed class PermitTimeoutException : PermitConnectionException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="operation">The operation that failed.</param>
    /// <param name="message">What went wrong.</param>
    public PermitTimeoutException(string operation, string message)
        : base(operation, message) { }
}
