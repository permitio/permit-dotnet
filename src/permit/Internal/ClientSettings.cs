namespace PermitSDK.Internal;

/// <summary>The settings of a client after all checks. They cannot change.</summary>
internal sealed record ClientSettings
{
    private static readonly TimeSpan ShortestLimit = TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan LongestLimit = TimeSpan.FromDays(1);

    public required Endpoint Api { get; init; }

    public required Endpoint Pdp { get; init; }

    public required TransportSettings Transport { get; init; }

    public required DecisionDefaults Decisions { get; init; }

    /// <summary>The scope that the options name, or null for that of the API key.</summary>
    public Scope? Scope { get; init; }

    /// <summary>Where the writes of facts go, and how long the PDP waits for them.</summary>
    public Facts Facts { get; init; } = Facts.ToApi;

    /// <summary>
    /// Checks the options. An option wins over its environment variable, and that over the default.
    /// </summary>
    /// <param name="options">The options.</param>
    /// <param name="variable">Returns the value of an environment variable, or null.</param>
    /// <exception cref="ArgumentException">
    /// A setting is missing or not valid. The exception names the option or the variable, and does
    /// not quote an API key or an address.
    /// </exception>
    public static ClientSettings From(PermitClientOptions options, Func<string, string?> variable)
    {
        var apiKey = KeyIn(options, variable);
        var (apiUrl, apiSetting) = options.ApiUrl is null
            ? AddressIn("PERMIT_API_URL", "https://api.permit.io", variable)
            : (options.ApiUrl, "options.ApiUrl");
        var (pdpUrl, pdpSetting) = options.PdpUrl is null
            ? AddressIn("PERMIT_PDP_URL", "http://localhost:7766", variable)
            : (options.PdpUrl, "options.PdpUrl");
        ArgumentOutOfRangeException.ThrowIfNegative(options.MaxRetries, "options.MaxRetries");
        var limit = CheckLimit(options.Timeout, "options.Timeout");
        return new ClientSettings
        {
            Api = Endpoint.Api(apiUrl, apiKey, apiSetting),
            Pdp = Endpoint.Pdp(pdpUrl, apiKey, pdpSetting),
            Transport = new TransportSettings
            {
                ApiLimit = CheckLimit(options.ApiTimeout ?? limit, "options.ApiTimeout"),
                PdpLimit = CheckLimit(options.PdpTimeout ?? limit, "options.PdpTimeout"),
                MaxRetries = options.MaxRetries,
                ConfigureHandler = options.ConfigureHandler,
            },
            Decisions = DecisionsIn(options),
            Scope = ScopeIn(options),
            Facts = FactsIn(options),
        };
    }

    private static ApiKey KeyIn(PermitClientOptions options, Func<string, string?> variable)
    {
        const string Name = "PERMIT_API_KEY";
        if (options.ApiKey is not null)
        {
            return new ApiKey(options.ApiKey);
        }
        return variable(Name) is { Length: > 0 } key
            ? new ApiKey(key, Name)
            : throw new ArgumentException(
                "There is no API key. Set ApiKey in the options, or the environment variable"
                    + $" {Name}.",
                "options.ApiKey"
            );
    }

    private static (Uri Url, string Setting) AddressIn(
        string name,
        string fallback,
        Func<string, string?> variable
    )
    {
        var text = variable(name) is { Length: > 0 } value ? value : fallback;
#pragma warning disable RS0030 // The address of a server from the settings, without any key.
        return Uri.TryCreate(text, UriKind.Absolute, out var url)
#pragma warning restore RS0030
            ? (url, name)
            : throw new ArgumentException("The address must start with http:// or https://.", name);
    }

    /// <summary>
    /// Returns a time limit that a timer can wait for. It has no value for no limit, because a call
    /// would then hold its caller for as long as a server stays silent.
    /// </summary>
    public static TimeSpan CheckLimit(TimeSpan limit, string setting) =>
        limit >= ShortestLimit && limit <= LongestLimit
            ? limit
            : throw new ArgumentOutOfRangeException(
                setting,
                "The time limit must be between a millisecond and a day."
            );

    private static DecisionDefaults DecisionsIn(PermitClientOptions options)
    {
        if (options.DefaultTenant is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(
                options.DefaultTenant,
                "options.DefaultTenant"
            );
        }
        return new DecisionDefaults(
            options.DefaultTenant,
            Values.Copy(options.Context, "options", "Context")
        );
    }

    private static Scope? ScopeIn(PermitClientOptions options)
    {
        if (options.Project is null && options.Environment is null)
        {
            return null;
        }
        if (options.Project is null)
        {
            throw new ArgumentException(
                "An environment needs its project. Set Project in the options too.",
                "options.Project"
            );
        }
        if (options.Environment is null)
        {
            throw new ArgumentException(
                "A project needs an environment. Set Environment in the options too.",
                "options.Environment"
            );
        }
        CheckKey(options.Project, "options.Project");
        CheckKey(options.Environment, "options.Environment");
        return new Scope { Project = options.Project, Environment = options.Environment };
    }

    private static Facts FactsIn(PermitClientOptions options)
    {
        if (options.WaitForSync is null && options.SyncPolicy is not null)
        {
            throw new ArgumentException(
                "The policy is for the end of a wait. Set WaitForSync in the options too.",
                "options.SyncPolicy"
            );
        }
        if (!options.FactsViaPdp)
        {
            return options.WaitForSync is null
                ? Facts.ToApi
                : throw new ArgumentException(
                    "Only the PDP can wait for a change. Set FactsViaPdp in the options too.",
                    "options.WaitForSync"
                );
        }
        if (options.Project is not null)
        {
            throw new ArgumentException(
                "With FactsViaPdp, the client uses the project and the environment of the API"
                    + " key, as the PDP does. Leave out Project and Environment.",
                "options.Project"
            );
        }
        var policy = SyncWait.CheckPolicy(options.SyncPolicy, "options.SyncPolicy");
        return new Facts
        {
            ViaPdp = true,
            Wait = options.WaitForSync is { } wait
                ? new SyncWait(SyncWait.CheckTimeout(wait, "options.WaitForSync"), policy)
                : null,
            Policy = policy,
        };
    }

    /// <summary>Refuses a key of a project or an environment that no path can hold.</summary>
    public static void CheckKey(string? key, string setting)
    {
        if (Route.ProblemOf(key, Target.Api) is { } problem)
        {
            throw new ArgumentException($"The key {problem}.", setting);
        }
    }
}
