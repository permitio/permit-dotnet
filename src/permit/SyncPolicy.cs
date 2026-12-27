namespace PermitSDK;

/// <summary>What a write does if its change does not reach the PDP within the wait.</summary>
public enum SyncPolicy
{
    /// <summary>The call returns, as if the change had reached the PDP.</summary>
    Ignore,

    /// <summary>
    /// The call throws a <see cref="PermitApiException"/> with status 424. Permit has made the
    /// change, and it can still reach the PDP later.
    /// </summary>
    Fail,
}
