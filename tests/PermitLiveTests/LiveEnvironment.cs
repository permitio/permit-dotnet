[assembly: AssemblyFixture(typeof(PermitLiveTests.LiveEnvironment))]
// Longer than WaitForAsync waits, because its message says more. The CI step ends after 25 minutes.
[assembly: PermitLiveTests.TestTimeLimit(minutes: 5)]

namespace PermitLiveTests;

/// <summary>
/// The scratch environment that all scenarios of a run share. CI deletes it as a whole, so a
/// scenario needs keys of its own and leaves its data there.
/// </summary>
public sealed partial class LiveEnvironment : IDisposable
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(2);

    public LiveEnvironment()
    {
        ProjectId = Variable("PERMIT_LIVE_PROJECT_ID");
        Id = Variable("PERMIT_LIVE_ENV_ID");
        Key = Variable("PERMIT_LIVE_ENV_KEY");
        reports = new Lazy<Task>(CreateReportsAsync);
        Permit = new Permit(Options("PERMIT_LIVE_ENV_API_KEY"));
        var viaPdp = Options("PERMIT_LIVE_ENV_API_KEY");
        viaPdp.FactsViaPdp = true;
        PermitViaPdp = new Permit(viaPdp);
        var ofProject = Options("PERMIT_LIVE_PROJECT_KEY");
        ofProject.Project = ProjectId;
        ofProject.Environment = Id;
        ProjectPermit = new Permit(ofProject);
    }

    public string ProjectId { get; }

    public string Id { get; }

    public string Key { get; }

    /// <summary>A client with the API key of the environment.</summary>
    public Permit Permit { get; }

    /// <summary>The same, but it sends the facts to the PDP container.</summary>
    public Permit PermitViaPdp { get; }

    /// <summary>A client with the API key of the project.</summary>
    public Permit ProjectPermit { get; }

    /// <summary>
    /// Repeats a call until its value is as wanted. Permit needs a while until a PDP has a change,
    /// and a read can lag behind a write.
    /// </summary>
    public static async Task<T> WaitForAsync<T>(
        string what,
        Func<Task<T>> call,
        Predicate<T> wanted
    )
    {
        var end = DateTime.UtcNow + Limit;
        while (true)
        {
            string last;
            try
            {
                var value = await call();
                if (wanted(value))
                {
                    return value;
                }
                last = $"The last value was {Show(value)}.";
            }
            catch (PermitException error)
            {
                last = $"The last call failed: {error.Message}";
            }
            if (DateTime.UtcNow > end)
            {
                Assert.Fail($"{what} did not happen in {Limit}. {last}");
            }
            await Task.Delay(Pause, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Repeats a call until it returns these items, in any order.</summary>
    public static Task<IReadOnlyList<string>> WaitForAsync(
        string what,
        Func<Task<IReadOnlyList<string>>> call,
        params string[] wanted
    ) => WaitForAsync(what, call, found => found.Order().SequenceEqual(wanted.Order()));

    /// <summary>Waits until a get no longer finds what was deleted.</summary>
    public static Task WaitUntilGoneAsync<T>(string what, Func<Task<T>> get) =>
        WaitForAsync(
            $"The end of {what}",
            async () =>
            {
                try
                {
                    await get();
                    return false;
                }
                catch (PermitNotFoundException)
                {
                    return true;
                }
            },
            gone => gone
        );

    public void Dispose()
    {
        Permit.Dispose();
        PermitViaPdp.Dispose();
        ProjectPermit.Dispose();
    }

    private static string Show(object? value) =>
        value is IEnumerable<string> items ? $"[{string.Join(", ", items)}]" : $"{value}";

    private static PermitClientOptions Options(string keyVariable) =>
        new()
        {
            ApiKey = Variable(keyVariable),
            ApiUrl = new Uri(Variable("PERMIT_LIVE_API_URL")),
            PdpUrl = new Uri(Variable("PERMIT_LIVE_PDP_URL")),
            ApiTimeout = WriteLimit.Timeout,
            MaxRetries = WriteLimit.MaxRetries,
        };

    private static string Variable(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException(
                $"Set {name}. CONTRIBUTING.md says how to run the live tests."
            )
            : value;
    }
}
