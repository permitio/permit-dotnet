namespace PermitSDK.Internal;

/// <summary>
/// The scope of a client. The first call that needs the scope of the API key reads it, and the
/// calls that come meanwhile wait for that read. If it has no result after some seconds, the next
/// call starts another one, because a reply can get lost. The first success of any read ends the
/// wait of all calls and is kept. A failure ends only the calls that wait for the read that failed.
/// </summary>
internal sealed class ScopeSource
{
    /// <summary>The age from which a read without a result gets no more callers.</summary>
    public static readonly TimeSpan LongestJoin = TimeSpan.FromSeconds(5);

    private readonly Lock gate = new();
    private readonly Func<Task<Scope>> read;
    private readonly TimeProvider time;

    // The reads without a result, as long as there is no success.
    private readonly List<TaskCompletionSource<Scope>> open = [];

    // The first success, and until then the youngest read, with its start.
    private Task<Scope>? current;
    private long start;

    /// <summary>Creates the source of a scope that is known already.</summary>
    public ScopeSource(Scope known)
        : this(() => Task.FromResult(known), TimeProvider.System) { }

    /// <summary>Creates a source that reads the scope of the API key.</summary>
    /// <param name="read">
    /// Reads the scope. It needs a time limit of its own, because no caller can end it. A second
    /// read can start before the first one ends.
    /// </param>
    /// <param name="time">The clock for the age of a read.</param>
    public ScopeSource(Func<Task<Scope>> read, TimeProvider time)
    {
        this.read = read;
        this.time = time;
    }

    /// <summary>
    /// Returns the scope. The token ends only the wait of this caller, and not the read that the
    /// others wait for.
    /// </summary>
    public Task<Scope> GetAsync(CancellationToken cancellationToken)
    {
        TaskCompletionSource<Scope>? own = null;
        Task<Scope> shared;
        lock (gate)
        {
            if (
                current is null or { IsFaulted: true }
                || (!current.IsCompleted && time.GetElapsedTime(start) >= LongestJoin)
            )
            {
                own = new TaskCompletionSource<Scope>(
                    TaskCreationOptions.RunContinuationsAsynchronously
                );
                open.Add(own);
                current = own.Task;
                start = time.GetTimestamp();
            }
            shared = current;
        }
        if (own is not null)
        {
            _ = ReadAsync(own);
        }
        return shared.WaitAsync(cancellationToken);
    }

    private async Task ReadAsync(TaskCompletionSource<Scope> own)
    {
        try
        {
            var scope = await read().ConfigureAwait(false);
            lock (gate)
            {
                if (!open.Contains(own))
                {
                    return;
                }
                current = own.Task;
                foreach (var waiting in open)
                {
                    waiting.SetResult(scope);
                }
                open.Clear();
            }
        }
#pragma warning disable CA1031 // Every failure goes to the callers that wait.
        catch (Exception e)
#pragma warning restore CA1031
        {
            lock (gate)
            {
                if (!open.Remove(own))
                {
                    return;
                }
                own.SetException(e);
            }
            // .NET reports a failed task whose exception nobody reads, and all callers can be gone.
            _ = own.Task.Exception;
        }
    }
}
