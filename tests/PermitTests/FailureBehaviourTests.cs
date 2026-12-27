using System.Collections.Concurrent;
using PermitSDK;

namespace PermitTests;

/// <summary>
/// What each method of the client and its services does when a server refuses or fails. An
/// application depends on it, and the compiler does not see a change. So <c>api/Behaviour.txt</c>
/// shows it for review, as a server sees it and not as the routes of the SDK describe it.
/// </summary>
public class FailureBehaviourTests
{
    private const string Now = "Retry-After: 0";
    private const string NotFound = """{"error_code":"NOT_FOUND"}""";

    private const string Head = """
        # What each method does when the server refuses or fails. The tests measure it.
        # method | request | sent again after | a 404 after a 500 | server, with FactsViaPdp

        """;

    private static readonly RawServer.Answer Unauthorized = RawServer.Status(401);

    private static readonly (string Name, RawServer.Answer Answer)[] Failures =
    [
        ("429", RawServer.Status(429, "", Now)),
        ("500", RawServer.Status(500, "", Now)),
        ("no reply", RawServer.Close),
        ("409", RawServer.Status(409, "", Now)),
    ];

    /// <summary>The methods of the client itself. The services have theirs by reflection.</summary>
    private static readonly Dictionary<string, Func<Permit, Task>> OfClient = new()
    {
        [nameof(Permit.BulkCheckAsync)] = permit =>
            permit.BulkCheckAsync([new CheckRequest("k", "k", InTenant)], null, Stop),
        [nameof(Permit.CheckAsync)] = permit => permit.CheckAsync("k", "k", InTenant, null, Stop),
        [nameof(Permit.CheckInAllTenantsAsync)] = permit =>
            permit.CheckInAllTenantsAsync("k", "k", "k", null, Stop),
        [nameof(Permit.CheckUrlAsync)] = permit =>
            permit.CheckUrlAsync("k", "GET", "https://app.example.com", "k", null, Stop),
        [nameof(Permit.FilterObjectsAsync)] = permit =>
            permit.FilterObjectsAsync("k", "k", ["k"], _ => InTenant, null, Stop),
        [nameof(Permit.GetAuthorizedUsersAsync)] = permit =>
            permit.GetAuthorizedUsersAsync("k", InTenant, null, Stop),
        [nameof(Permit.GetScopeAsync)] = permit => permit.GetScopeAsync(Stop),
        [nameof(Permit.GetUserPermissionsAsync)] = permit =>
            permit.GetUserPermissionsAsync(new UserPermissionsQuery("k"), Stop),
        [nameof(Permit.GetUserTenantsAsync)] = permit =>
            permit.GetUserTenantsAsync("k", null, Stop),
        [nameof(Permit.ListAllLocalRoleAssignmentsAsync)] = permit =>
            permit.ListAllLocalRoleAssignmentsAsync(null, Stop).ToListAsync(Stop).AsTask(),
        [nameof(Permit.ListLocalRoleAssignmentsAsync)] = permit =>
            permit.ListLocalRoleAssignmentsAsync(null, Stop),
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static Resource InTenant => new("k") { Tenant = "k" };

    [Fact]
    public async Task The_behaviour_is_the_reviewed_one()
    {
        var methods = ServiceTests
            .Methods.Select(row => row.Data)
            .Select(name => new Method(name, OfService(name), HasScope: true))
            .Concat(
                // A client with a scope would not ask for it.
                OfClient.Select(call => new Method($"Permit.{call.Key}", call.Value, false))
            );
        var lines = new ConcurrentBag<string>();
        await Parallel.ForEachAsync(
            methods,
            new ParallelOptions { MaxDegreeOfParallelism = 32, CancellationToken = Stop },
            async (method, _) => lines.Add(await DescribeAsync(method))
        );
        Snapshot.Check(
            "api/Behaviour.txt",
            Head.ReplaceLineEndings("\n")
                + string.Join("\n", lines.Order(StringComparer.Ordinal))
                + "\n"
        );
    }

    [Fact]
    public void The_behaviour_covers_every_method_of_the_client() =>
        Assert.Equal(
            SdkMethods
                .All.Where(method => method.DeclaringType == typeof(Permit))
                .Where(method => method.ReturnType.IsGenericType)
                .Select(method => method.Name)
                .Distinct()
                .Order(StringComparer.Ordinal),
            OfClient.Keys.Order(StringComparer.Ordinal)
        );

    private static Func<Permit, Task> OfService(string method) =>
        permit => ServiceTests.RunAsync(ServiceTests.ServiceOf(permit, method), method, Stop);

    private static async Task<string> DescribeAsync(Method method)
    {
        var request = (await SendAsync(method, Unauthorized)).Requests[0];
        var repeated = new List<string>();
        foreach (var (name, answer) in Failures)
        {
            if ((await SendAsync(method, answer, Unauthorized)).Requests.Count > 1)
            {
                repeated.Add(name);
            }
        }
        var missing = "is not reached";
        if (repeated.Contains("500"))
        {
            var (_, error) = await SendAsync(
                method,
                RawServer.Status(500, "", Now),
                RawServer.Status(404, NotFound)
            );
            missing = error is null ? "is done" : $"throws {error.GetType().Name}";
        }
        var viaPdp = (await SendAsync(method, true, Unauthorized)).Requests[0];
        return string.Join(
            " | ",
            method.Name,
            request.Line.Replace(" HTTP/1.1", "", StringComparison.Ordinal),
            repeated.Count == 0 ? "nothing" : string.Join(", ", repeated),
            missing,
            viaPdp.Line.Contains(" /v2/", StringComparison.Ordinal) ? "API" : "PDP"
        );
    }

    private static Task<Result> SendAsync(Method method, params RawServer.Answer[] answers) =>
        SendAsync(method, false, answers);

    private static async Task<Result> SendAsync(
        Method method,
        bool factsViaPdp,
        params RawServer.Answer[] answers
    )
    {
        using var server = new RawServer(answers);
        using var permit = Calls.ClientOf(server, options =>
        {
            options.FactsViaPdp = factsViaPdp;
            if (factsViaPdp || !method.HasScope)
            {
                (options.Project, options.Environment) = (null, null);
            }
        });
        PermitException? error = null;
        try
        {
            await method.Call(permit);
        }
        catch (PermitException e)
        {
            error = e;
        }
        return new Result(server.Requests, error);
    }

    private sealed record Method(string Name, Func<Permit, Task> Call, bool HasScope);

    /// <summary>What the server got, and how the call ended.</summary>
    private sealed record Result(IReadOnlyList<RawServer.Request> Requests, PermitException? Error);
}
