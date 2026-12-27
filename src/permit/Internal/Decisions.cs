using System.Globalization;
using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>
/// Asks the PDP for decisions. Only the JSON value <c>true</c> allows and only <c>false</c> denies.
/// Anything else throws.
/// </summary>
/// <param name="caller">Sends the questions.</param>
/// <param name="defaults">What the client adds to each of them.</param>
internal sealed class Decisions(Caller caller, DecisionDefaults defaults)
{
    private const string Context = "context";

    public DecisionDefaults Defaults => defaults;

    public Task<bool> CheckAsync(CheckRequest check, CancellationToken cancellationToken)
    {
        var asked = Complete(check, defaults);
        var call = new Call(Routes.Client.Check) { Headers = HeadersFor(asked.Resource.Tenant!) };
        return caller.SendAsync(
            call.WithBody(asked, CheckRequest.WriteJson),
            ReadDecision,
            cancellationToken
        );
    }

    public Task<IReadOnlyList<bool>> BulkCheckAsync(
        IReadOnlyList<CheckRequest> checks,
        IReadOnlyDictionary<string, object?>? context,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(checks);
        var shared = defaults with { Context = defaults.ContextWith(context) };
        IReadOnlyList<CheckRequest> asked =
        [
            .. checks.Select(check =>
                check is null
                    ? throw new ArgumentException("A check is null.", nameof(checks))
                    : Complete(check, shared)
            ),
        ];
        var call = new Call(Routes.Client.BulkCheck);
        var count = asked.Count;
        return count == 0
            ? caller.AnswerAsync<IReadOnlyList<bool>>(call.Route, [], cancellationToken)
            : caller.SendAsync(
                call.WithBody(asked, JsonOutput.List<CheckRequest>(CheckRequest.WriteJson)),
                json => ReadDecisions(json, count),
                cancellationToken
            );
    }

    public Task<IReadOnlyList<TenantDetails>> CheckInAllTenantsAsync(
        CheckRequest check,
        CancellationToken cancellationToken
    )
    {
        // The PDP asks for each tenant by itself, so a tenant in the context would be a wrong one.
        var asked = check with { Context = defaults.ContextWith(check.Context) };
        return caller.SendAsync(
            new Call(Routes.Client.CheckInAllTenants).WithBody(asked, CheckRequest.WriteJson),
            ReadAllowedTenants,
            cancellationToken
        );
    }

    public Task<bool> CheckUrlAsync(
        User user,
        string httpMethod,
        string url,
        string tenant,
        IReadOnlyDictionary<string, object?>? context,
        CancellationToken cancellationToken
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(httpMethod);
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        ArgumentException.ThrowIfNullOrWhiteSpace(tenant);
        var merged = defaults.ContextWith(context);
        // A URL can have a token in its query.
        var call = new Call(Routes.Client.CheckUrl)
        {
            Headers = HeadersFor(tenant),
            PossibleSecrets = [.. Call.PartsOf(url)],
        };
        return caller.SendAsync(call.WithBody(user, Write), ReadDecision, cancellationToken);

        void Write(JsonOutput json, User value)
        {
            var fields = json.Object("UrlCheck");
            fields.Required("user", value, User.WriteJson);
            fields.Required("http_method", httpMethod, JsonOutput.Text);
            fields.Required("url", url, JsonOutput.Text);
            fields.Required("tenant", tenant, JsonOutput.Text);
            fields.Optional(Context, Values.UnlessEmpty(merged), JsonOutput.AnyObject);
            fields.End();
        }
    }

    public Task<IReadOnlyDictionary<string, ObjectPermissions>> GetUserPermissionsAsync(
        UserPermissionsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var asked = query with { Context = defaults.ContextWith(query.Context) };
        return caller.SendAsync(
            new Call(Routes.Client.GetUserPermissions).WithBody(
                asked,
                UserPermissionsQuery.WriteJson
            ),
            JsonInput.Map(ObjectPermissions.ReadJson),
            cancellationToken
        );
    }

    public Task<IReadOnlyList<TenantDetails>> GetUserTenantsAsync(
        User user,
        IReadOnlyDictionary<string, object?>? context,
        CancellationToken cancellationToken
    )
    {
        var merged = defaults.ContextWith(context);
        return caller.SendAsync(
            new Call(Routes.Client.GetUserTenants).WithBody(user, Write),
            JsonInput.List(TenantDetails.ReadJson),
            cancellationToken
        );

        void Write(JsonOutput json, User value)
        {
            var fields = json.Object("UserTenantsQuery");
            fields.Required("user", value, User.WriteJson);
            fields.Optional(Context, Values.UnlessEmpty(merged), JsonOutput.AnyObject);
            fields.End();
        }
    }

    public Task<AuthorizedUsers> GetAuthorizedUsersAsync(
        string action,
        Resource resource,
        IReadOnlyDictionary<string, object?>? context,
        CancellationToken cancellationToken
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentNullException.ThrowIfNull(resource);
        var asked = resource.WithTenant(defaults.Tenant);
        var merged = defaults.ContextWith(context);
        return caller.SendAsync(
            new Call(Routes.Client.GetAuthorizedUsers).WithBody(asked, Write),
            AuthorizedUsers.ReadJson,
            cancellationToken
        );

        void Write(JsonOutput json, Resource value)
        {
            var fields = json.Object("AuthorizedUsersQuery");
            fields.Required("action", action, JsonOutput.Text);
            fields.Required("resource", value, Resource.WriteJson);
            fields.Optional(Context, Values.UnlessEmpty(merged), JsonOutput.AnyObject);
            fields.End();
        }
    }

    /// <summary>Returns the items that a decision allows, in their order.</summary>
    public static async Task<IReadOnlyList<T>> KeepAllowedAsync<T>(
        IReadOnlyList<T> items,
        Task<IReadOnlyList<bool>> asked
    )
    {
        var decisions = await asked.ConfigureAwait(false);
        return [.. items.Where((_, index) => decisions[index])];
    }

    /// <summary>Returns a check with its tenant and its whole context.</summary>
    private static CheckRequest Complete(CheckRequest check, DecisionDefaults shared) =>
        check with
        {
            Resource = check.Resource.WithTenant(shared.Tenant),
            Context = shared.ContextWith(check.Context),
        };

    /// <summary>
    /// Names the tenant for a proxy in front of several PDPs. The PDP reads it from the body, so a
    /// key that a header cannot hold is only there.
    /// </summary>
    private static Dictionary<string, string> HeadersFor(string tenant) =>
        tenant.All(c => c is >= '!' and <= '~') ? new() { ["X-Tenant-ID"] = tenant } : [];

    private static bool ReadDecision(JsonInput json) =>
        json.Object("Decision").Required("allow", JsonInput.Boolean);

    private static IReadOnlyList<bool> ReadDecisions(JsonInput json, int checks)
    {
        var found = json.Object("BulkDecision").Required("allow", JsonInput.List(ReadDecision));
        if (found.Count == checks)
        {
            return found;
        }
        var hint =
            found.Count == 0
                ? ". A container older than 0.9.0 gives none until its policy is loaded"
                : "";
        throw new JsonException(
            string.Create(
                CultureInfo.InvariantCulture,
                $"the reply has {found.Count} decisions for {checks} checks."
                    + $" Check the version and the logs of the PDP{hint}"
            )
        );
    }

    private static IReadOnlyList<TenantDetails> ReadAllowedTenants(JsonInput json) =>
        [
            .. json.Object("AllowedTenants")
                .Required("allowed_tenants", JsonInput.List(ReadTenantDecision))
                .Where(decision => decision.IsAllowed)
                .Select(decision => decision.Tenant),
        ];

    /// <summary>Reads an entry. The policy can list a tenant that it denies.</summary>
    private static (bool IsAllowed, TenantDetails Tenant) ReadTenantDecision(JsonInput json)
    {
        var fields = json.Object("TenantDecision");
        return (
            fields.Required("allow", JsonInput.Boolean),
            fields.Required("tenant", TenantDetails.ReadJson)
        );
    }
}

/// <summary>What a client adds to its questions.</summary>
/// <param name="Tenant">
/// The tenant of a resource that names none, or null to refuse such a resource.
/// </param>
/// <param name="Context">A result of <see cref="Values.Copy"/>.</param>
internal sealed record DecisionDefaults(
    string? Tenant,
    IReadOnlyDictionary<string, object?> Context
)
{
    public static readonly DecisionDefaults OfTestDouble = new("default", Values.None);

    /// <summary>Returns the context merged with that of a question, which wins.</summary>
    /// <exception cref="ArgumentException">JSON does not have one of the values.</exception>
    public IReadOnlyDictionary<string, object?> ContextWith(
        IReadOnlyDictionary<string, object?>? own
    ) => Values.Merge(Context, Values.Copy(own, "Request", "context"));
}
