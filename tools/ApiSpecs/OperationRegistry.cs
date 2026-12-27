using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>
/// Compares operations.json, the decision of the SDK for every operation, with the corrected specs
/// and with the methods in methods.json.
/// </summary>
internal sealed class OperationRegistry
{
    private const string Api = "api";
    private const string Pdp = "pdp";
    private const string Covered = "covered";
    private const string Excluded = "excluded";
    private const string Client = "Permit";
    private const string ApiFacts = " /v2/facts/{proj_id}/{env_id}/";
    private const string PdpFacts = " /facts/";

    private static readonly HashSet<string> RowKeys =
    [
        "route",
        "id",
        "stage",
        "servedBy",
        "reply",
        "pageLimit",
        "requires",
        "parameters",
        "sends",
        "returns",
        "status",
        "service",
        "method",
        "noMethod",
        "pdpRoute",
        "retry",
        "reason",
        "note",
    ];

    private static readonly string[] CoveredOnly =
    [
        "service",
        "method",
        "noMethod",
        "pdpRoute",
        "retry",
        "reply",
        "pageLimit",
        "requires",
        "parameters",
        "sends",
        "returns",
    ];

    private static readonly string[] Retries =
    [
        "after-failure",
        "after-refusal",
        "after-failure-or-conflict",
        "never",
    ];

    private readonly JsonObject reasons;
    private readonly Dictionary<string, string?> methods;
    private readonly Dictionary<string, JsonObject> apiRows = [];
    private readonly Dictionary<string, JsonObject> pdpRows = [];
    private readonly List<string> problems = [];

    private OperationRegistry(JsonObject reasons, JsonObject methods)
    {
        this.reasons = reasons;
        this.methods = TargetMethods.Read(methods, problems);
    }

    /// <summary>What the specs say about a route. ServedBy is null outside the PDP.</summary>
    private sealed record Expected(Operation Operation, string? ServedBy, Contract Contract);

    /// <summary>
    /// Returns each way in which the registry does not match the specs or the methods.
    /// </summary>
    public static List<string> Check(
        JsonObject registry,
        JsonObject methods,
        IReadOnlyDictionary<string, JsonObject> specs
    )
    {
        if (
            !JsonText.HasExactly(registry, "reasons", Api, Pdp)
            || registry["reasons"] is not JsonObject reasons
        )
        {
            return ["operations.json must have exactly the keys reasons, api and pdp."];
        }
        var check = new OperationRegistry(reasons, methods);
        check.CheckSection(
            registry,
            Api,
            OperationsOf(specs[PinnedSpecs.ControlPlane], null),
            check.apiRows
        );
        check.CheckSection(registry, Pdp, PdpOperations(specs), check.pdpRows);
        check.CheckPdpFacts();
        check.CheckMethodsAreSent();
        check.CheckReasonsAreUsed();
        return check.problems;
    }

    /// <summary>Returns the routes of the API that the SDK covers.</summary>
    public static HashSet<string> CoveredApiRoutes(JsonObject registry) =>
        [.. CoveredApiRows(registry).Keys];

    /// <summary>
    /// Returns the rows of the operations of the API that the SDK covers, by route.
    /// </summary>
    public static Dictionary<string, JsonObject> CoveredApiRows(JsonObject registry) =>
        JsonText.Objects(registry, Api).Where(IsTargeted).ToDictionary(RouteOf);

    /// <summary>Counts the operations and the methods.</summary>
    public static string Summary(JsonObject registry, JsonObject methods)
    {
        JsonObject[] rows =
        [
            .. JsonText.Objects(registry, Api),
            .. JsonText.Objects(registry, Pdp),
        ];
        JsonObject[] covered = [.. rows.Where(IsTargeted)];
        var stable = covered.Count(row => JsonText.Member(row, "stage") == "stable");
        var pdp = covered.Count(row => row.ContainsKey("pdpRoute"));
        JsonObject[] targets = [.. JsonText.Objects(methods, "methods")];
        var services = targets
            .Select(row => JsonText.Member(row, "service"))
            .Where(service => service != Client)
            .Distinct()
            .Count();
        return $"{rows.Length} operations: {covered.Length} covered ({stable} stable, "
            + $"{covered.Length - stable} early access, {pdp} also through the PDP), "
            + $"{rows.Length - covered.Length} excluded. "
            + $"{targets.Length} methods on {services} services and the client.";
    }

    private static bool IsTargeted(JsonObject row) => JsonText.Member(row, "status") != Excluded;

    private static string RouteOf(JsonObject row) =>
        JsonText.Member(row, "route")
        ?? throw new InvalidDataException(
            $"operations.json has a row without a route: {row.ToJsonString()}"
        );

    private static Dictionary<string, Expected> OperationsOf(JsonObject spec, string? servedBy)
    {
        var operations = new Dictionary<string, Expected>();
        foreach (var operation in Operation.Of(spec))
        {
            var contract = new Contract();
            contract.Add(operation.Definition, spec);
            operations.Add(operation.Route, new Expected(operation, servedBy, contract));
        }
        return operations;
    }

    /// <summary>
    /// Merges both PDPs. The operation of the container wins, because it serves every route. The
    /// contract is that of both, because the client does not know which PDP it calls.
    /// </summary>
    private static Dictionary<string, Expected> PdpOperations(
        IReadOnlyDictionary<string, JsonObject> specs
    )
    {
        var operations = OperationsOf(specs[PinnedSpecs.PdpContainer], "container");
        var cloudSpec = specs[PinnedSpecs.PdpCloud];
        foreach (var (route, cloud) in OperationsOf(cloudSpec, "cloud"))
        {
            if (operations.TryGetValue(route, out var container))
            {
                container.Contract.Add(cloud.Operation.Definition, cloudSpec);
                operations[route] = container with { ServedBy = "container+cloud" };
            }
            else
            {
                operations.Add(route, cloud);
            }
        }
        return operations;
    }

    private void CheckSection(
        JsonObject registry,
        string section,
        Dictionary<string, Expected> expected,
        Dictionary<string, JsonObject> rows
    )
    {
        foreach (var row in JsonText.Objects(registry, section))
        {
            var route = RouteOf(row);
            if (!rows.TryAdd(route, row))
            {
                problems.Add($"Duplicate row: {route}");
                continue;
            }
            CheckDecision(row, route);
            if (expected.TryGetValue(route, out var spec))
            {
                CheckFacts(row, route, spec);
            }
            else
            {
                problems.Add($"Stale row: {route} is not in the {section} spec.");
            }
        }
        foreach (var (route, spec) in expected.Where(entry => !rows.ContainsKey(entry.Key)))
        {
            problems.Add(
                $"Missing row: {route} ({spec.Operation.Id}, {spec.Operation.Stage}) has "
                    + "no row in operations.json. Decide whether the SDK covers it."
            );
        }
    }

    private void CheckFacts(JsonObject row, string route, Expected spec)
    {
        CheckFact(row, route, "id", spec.Operation.Id);
        CheckFact(row, route, "stage", spec.Operation.Stage);
        CheckFact(row, route, "servedBy", spec.ServedBy);
        if (JsonText.Member(row, "status") == Covered)
        {
            CheckFact(row, route, "reply", spec.Contract.Reply);
            CheckFact(row, route, "pageLimit", spec.Contract.PageLimit);
            CheckFact(row, route, "requires", spec.Contract.Requires);
            CheckFact(row, route, "parameters", spec.Contract.Parameters);
            CheckFact(row, route, "sends", spec.Contract.Sends);
            CheckFact(row, route, "returns", spec.Contract.Returns);
        }
    }

    private void CheckFact(JsonObject row, string route, string key, string? value)
    {
        var actual = JsonText.Member(row, key);
        if (actual != value)
        {
            var expected = value is null ? "has none" : $"says {value}";
            problems.Add(
                $"{route}: {key} is {actual ?? "missing"}, but the spec {expected}. Decide again."
            );
        }
    }

    private void CheckDecision(JsonObject row, string route)
    {
        foreach (var (key, _) in row.Where(member => !RowKeys.Contains(member.Key)))
        {
            problems.Add($"{route}: unknown key {key}.");
        }
        switch (JsonText.Member(row, "status"))
        {
            case Covered:
                CheckCovered(row, route);
                break;
            case Excluded:
                CheckExcluded(row, route);
                break;
            case var status:
                problems.Add($"{route}: {Unusable("status", status)}. Use covered or excluded.");
                break;
        }
    }

    private void CheckCovered(JsonObject row, string route)
    {
        if (row.ContainsKey("reason"))
        {
            problems.Add($"{route}: only an excluded row has a reason.");
        }
        var name = TargetMethods.NameOf(row);
        var isNamed = row.ContainsKey("noMethod")
            ? !row.ContainsKey("service")
                && !row.ContainsKey("method")
                && !string.IsNullOrWhiteSpace(JsonText.Member(row, "noMethod"))
            : name is not null;
        var retry = JsonText.Member(row, "retry");
        if (!isNamed)
        {
            problems.Add($"{route}: give a service and a method, or noMethod with why.");
        }
        else if (name is null)
        {
            if (retry is not null)
            {
                problems.Add($"{route}: a row with noMethod has no retry.");
            }
        }
        else
        {
            if (!Retries.Contains(retry))
            {
                problems.Add(
                    $"{route}: {Unusable("retry", retry)}. Use one of "
                        + $"{string.Join(", ", Retries)}."
                );
            }
            CheckMethod(route, name);
        }
    }

    private void CheckMethod(string route, string name)
    {
        // CheckPdpFacts compares the second route of a method with its first one.
        if (route.Contains(PdpFacts, StringComparison.Ordinal))
        {
            return;
        }
        if (!methods.TryGetValue(name, out var sent))
        {
            problems.Add($"{route}: {name} is not in methods.json.");
        }
        else if (sent != route)
        {
            problems.Add($"{route}: methods.json says that {name} sends {sent ?? "no request"}.");
        }
    }

    private void CheckExcluded(JsonObject row, string route)
    {
        var reason = JsonText.Member(row, "reason");
        if (reason is null || !reasons.ContainsKey(reason))
        {
            problems.Add($"{route}: reason must be a key of reasons.");
        }
        foreach (var key in CoveredOnly.Where(row.ContainsKey))
        {
            problems.Add($"{route}: an excluded row only has a reason, not {key}.");
        }
    }

    private static string Unusable(string key, string? value) =>
        value is null ? $"{key} is missing" : $"unknown {key} {value}";

    /// <summary>
    /// A write of facts has a second route on the PDP. Both rows name the same method, and the row
    /// of the API names the route of the PDP.
    /// </summary>
    private void CheckPdpFacts()
    {
        foreach (var (route, row) in apiRows.Concat(pdpRows))
        {
            if (JsonText.Member(row, "pdpRoute") is not { } pdpRoute)
            {
                continue;
            }
            var possible = route.Replace(ApiFacts, PdpFacts);
            if (possible == route)
            {
                problems.Add($"{route}: only a facts route of the API has a pdpRoute.");
            }
            else if (possible != pdpRoute)
            {
                problems.Add($"{route}: pdpRoute can only be {possible}.");
            }
            else if (!pdpRows.ContainsKey(pdpRoute))
            {
                problems.Add($"{route}: {pdpRoute} has no row under pdp.");
            }
        }
        foreach (var (route, row) in pdpRows)
        {
            var apiRoute = route.Replace(PdpFacts, ApiFacts);
            if (apiRoute == route || !row.ContainsKey("method"))
            {
                continue;
            }
            if (
                !apiRows.TryGetValue(apiRoute, out var api)
                || JsonText.Member(api, "pdpRoute") != route
            )
            {
                problems.Add($"{route}: name it as the pdpRoute of {apiRoute}.");
            }
            else if (
                TargetMethods.NameOf(row) != TargetMethods.NameOf(api)
                || JsonText.Member(row, "retry") != JsonText.Member(api, "retry")
            )
            {
                problems.Add($"{route}: service, method and retry must be those of {apiRoute}.");
            }
        }
    }

    private void CheckMethodsAreSent()
    {
        var routes = apiRows
            .Concat(pdpRows)
            .Where(entry => IsTargeted(entry.Value))
            .Select(entry => entry.Key)
            .ToHashSet();
        foreach (var (name, route) in methods)
        {
            if (route is not null && !routes.Contains(route))
            {
                problems.Add($"{name} sends {route}, which no covered row has.");
            }
        }
    }

    private void CheckReasonsAreUsed()
    {
        var used = apiRows
            .Values.Concat(pdpRows.Values)
            .Select(row => JsonText.Member(row, "reason"))
            .ToHashSet();
        foreach (var (reason, _) in reasons.Where(entry => !used.Contains(entry.Key)))
        {
            problems.Add($"No row uses the reason {reason}.");
        }
    }
}
