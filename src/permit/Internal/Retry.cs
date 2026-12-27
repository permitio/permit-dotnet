namespace PermitSDK.Internal;

/// <summary>When the SDK can send a request again without doing its work twice.</summary>
internal enum Retry
{
    /// <summary>After status 429, after a 5xx status and after a lost reply.</summary>
    AfterFailure,

    /// <summary>
    /// After status 429 only. After another failure the server may have done the work, such as a
    /// create. It cannot have done it if the connection never opened, but the SDK is cautious and
    /// does not repeat the request then either.
    /// </summary>
    AfterRefusal,

    /// <summary>As <see cref="AfterFailure"/>, and after status 409.</summary>
    AfterFailureOrConflict,

    /// <summary>Never, because a second request does something new.</summary>
    Never,
}

internal static class RetryRules
{
    /// <summary>Returns whether to send a request again after a reply.</summary>
    /// <param name="rule">The rule of the operation.</param>
    /// <param name="status">The status of the reply.</param>
    /// <param name="unclear">
    /// Whether the server may have acted on an earlier attempt. It can still be at work on that
    /// one, and answers 409 until it is done.
    /// </param>
    public static bool CoversStatus(this Retry rule, int status, bool unclear) =>
        status switch
        {
            409 => rule == Retry.AfterFailureOrConflict || (rule.CoversLostReply() && unclear),
            429 => rule != Retry.Never,
            _ => IsServerError(status) && rule.CoversLostReply(),
        };

    /// <summary>Returns whether to send a request again that got no complete reply.</summary>
    public static bool CoversLostReply(this Retry rule) =>
        rule is Retry.AfterFailure or Retry.AfterFailureOrConflict;

    /// <summary>Returns whether a status does not tell if the server did the work.</summary>
    public static bool IsServerError(int status) => status is >= 500 and <= 599;
}
