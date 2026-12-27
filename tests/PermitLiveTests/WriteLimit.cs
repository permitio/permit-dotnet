namespace PermitLiveTests;

/// <summary>
/// The API limits how many writes it takes in a minute, and answers 429 to those beyond. A run
/// reaches that when the API is quick. The default settings of a client give up after about a
/// second, so the scenarios wait with these. <c>PermitTests</c> uses this too.
/// </summary>
internal static class WriteLimit
{
    /// <summary>Only <see cref="Timeout"/> ends the attempts.</summary>
    public const int MaxRetries = int.MaxValue;

    /// <summary>
    /// Longer than the minute, and shorter than a test may take. A call that the API still refuses
    /// then fails with the status 429.
    /// </summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);
}
