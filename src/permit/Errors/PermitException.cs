namespace PermitSDK;

/// <summary>
/// A call that failed. The SDK never turns a failure into a decision: a check that throws did not
/// allow or deny anything.
/// </summary>
/// <remarks>
/// No message, property or inner exception holds the API key, a request header or a raw reply. A
/// call that the application cancels throws <see cref="OperationCanceledException"/> instead. An
/// application can create the exceptions itself, to throw them from a test double.
/// </remarks>
public abstract class PermitException : Exception
{
    private protected PermitException(string operation, string message, Exception? innerException)
        : base($"{operation}: {message}", innerException) => Operation = operation;

    /// <summary>
    /// The method that failed, such as <c>CheckAsync</c> or <c>Users.GetAsync</c>. The log of
    /// the client shows the same name.
    /// </summary>
    public string Operation { get; }
}
