using System.Globalization;

namespace PermitSDK.Internal;

/// <summary>
/// Where the writes of facts go: to the API, or through the PDP, which can wait until it has the
/// change.
/// </summary>
internal sealed record Facts
{
    /// <summary>Facts that go to the API, as all other calls do.</summary>
    public static readonly Facts ToApi = new();

    /// <summary>
    /// Whether the writes that have a route on the PDP go there. All others go to the API.
    /// </summary>
    public bool ViaPdp { get; init; }

    /// <summary>
    /// Whether the calls act on another scope than that of the API key. The PDP cannot follow.
    /// </summary>
    public bool IsOtherScope { get; init; }

    /// <summary>How long the PDP waits, or null to leave that to its own settings.</summary>
    public SyncWait? Wait { get; init; }

    /// <summary>The policy of the client, for each wait that has none of its own.</summary>
    public SyncPolicy? Policy { get; init; }

    /// <summary>Whether to refuse each call that the PDP cannot wait for.</summary>
    public bool MustWait { get; init; }

    /// <summary>Returns facts with a wait, which refuse each call that cannot wait.</summary>
    /// <param name="timeout">The longest wait.</param>
    /// <param name="policy">What happens after it, or null for the policy of the client.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The wait or the policy is not valid.
    /// </exception>
    /// <exception cref="InvalidOperationException">Facts do not go through the PDP.</exception>
    public Facts WithWait(TimeSpan timeout, SyncPolicy? policy)
    {
        var wait = new SyncWait(
            SyncWait.CheckTimeout(timeout, nameof(timeout)),
            SyncWait.CheckPolicy(policy, nameof(policy)) ?? Policy
        );
        return ViaPdp
            ? this with
            {
                Wait = wait,
                MustWait = true,
            }
            : throw new InvalidOperationException(
                "Only the PDP can wait for a change. Set FactsViaPdp in the options of the client."
            );
    }

    /// <summary>Returns a call with the route and the headers that it is sent with.</summary>
    /// <exception cref="InvalidOperationException">
    /// The PDP cannot wait for the call, or would use the wrong environment.
    /// </exception>
    public Call Prepare(Call call)
    {
        var route = call.Route;
        if (!ViaPdp || route.OnPdp is null)
        {
            return MustWait
                ? throw new InvalidOperationException(
                    $"The PDP cannot wait for {route.Operation}. Call it on a service without a"
                        + " wait of its own."
                )
                : call;
        }
        if (IsOtherScope)
        {
            throw new InvalidOperationException(
                $"{route.Operation} cannot use the scope of WithScope, because the PDP writes to"
                    + " the environment of its own API key. Use a client without FactsViaPdp for"
                    + " another scope."
            );
        }
        // A call can have a stricter rule than its operation.
        var sent = call with { Route = route.OnPdp with { Retry = route.Retry } };
        return Wait is null
            ? sent
            : sent with
            {
                Headers = Wait.Headers(),
                ServerWait = Wait.Timeout,
            };
    }
}

/// <summary>How long the PDP holds its answer to a write until it has the change.</summary>
/// <param name="Timeout">The longest wait. Zero asks for none.</param>
/// <param name="Policy">What happens after it, or null to leave that to the PDP.</param>
internal sealed record SyncWait(TimeSpan Timeout, SyncPolicy? Policy)
{
    private static readonly TimeSpan Longest = TimeSpan.FromDays(1);

    /// <summary>Returns a wait that a time limit can be extended by.</summary>
    public static TimeSpan CheckTimeout(TimeSpan timeout, string setting) =>
        timeout >= TimeSpan.Zero && timeout <= Longest
            ? timeout
            : throw new ArgumentOutOfRangeException(
                setting,
                "The wait must be between zero and a day."
            );

    /// <summary>Refuses a number that is no policy.</summary>
    public static SyncPolicy? CheckPolicy(SyncPolicy? policy, string setting) =>
        policy is null or SyncPolicy.Ignore or SyncPolicy.Fail
            ? policy
            : throw new ArgumentOutOfRangeException(setting, "There is no such policy.");

    /// <summary>Returns the headers that ask for the wait.</summary>
    public IReadOnlyDictionary<string, string> Headers()
    {
        var headers = new Dictionary<string, string>
        {
            ["X-Wait-Timeout"] = Timeout.TotalSeconds.ToString(
                "0.#######",
                CultureInfo.InvariantCulture
            ),
        };
        if (Policy is not null)
        {
            headers["X-Timeout-Policy"] = Policy == SyncPolicy.Fail ? "fail" : "ignore";
        }
        return headers;
    }
}
