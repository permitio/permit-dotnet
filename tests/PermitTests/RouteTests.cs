using System.Reflection;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitTests;

public class RouteTests
{
    private static readonly Dictionary<string, Retry> Retries = new()
    {
        ["after-failure"] = Retry.AfterFailure,
        ["after-refusal"] = Retry.AfterRefusal,
        ["after-failure-or-conflict"] = Retry.AfterFailureOrConflict,
        ["never"] = Retry.Never,
    };

    /// <summary>The routes of the SDK by the method and the path that they send.</summary>
    internal static Dictionary<string, Route> Sent { get; } =
        typeof(Routes)
            .GetNestedTypes()
            .SelectMany(service => service.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Select(field => (Route)field.GetValue(null)!)
            .SelectMany(route => route.OnPdp is null ? [route] : new[] { route, route.OnPdp })
            .ToDictionary(route => $"{route.Method} {route.Template}");

    [Fact]
    public void The_sdk_has_the_covered_operations_of_the_registry()
    {
        using var registry = JsonDocument.Parse(
            File.ReadAllText(Repository.PathOf("api-specs/operations.json"))
        );
        var expected = new Dictionary<string, Route>();
        foreach (var target in new[] { Target.Pdp, Target.Api })
        {
            var section = target == Target.Pdp ? "pdp" : "api";
            foreach (var row in registry.RootElement.GetProperty(section).EnumerateArray())
            {
                if (!row.TryGetProperty("method", out var method))
                {
                    continue;
                }
                var name = row.GetProperty("route").GetString()!;
                var service = row.GetProperty("service").GetString();
                expected[name] = new Route(
                    service == "Permit" ? $"{method}" : $"{service}.{method}",
                    target,
                    new HttpMethod(name.Split(' ')[0]),
                    name.Split(' ')[1],
                    Retries[row.GetProperty("retry").GetString()!]
                )
                {
                    OnPdp = row.TryGetProperty("pdpRoute", out var pdp) ? expected[$"{pdp}"] : null,
                    PageLimit = row.TryGetProperty("pageLimit", out var limit)
                        ? limit.GetInt32()
                        : null,
                    IsContainerOnly =
                        row.TryGetProperty("servedBy", out var servedBy)
                        && servedBy.GetString() == "container",
                };
            }
        }
        Assert.Equal(expected.OrderBy(route => route.Key), Sent.OrderBy(route => route.Key));
    }

    /// <summary>
    /// A path gets its keys from <see cref="Route.Path"/>, which checks each of them for the server
    /// of the route. So no other code may make a route, or change its server or template. The test
    /// reads the compiled code of the SDK.
    /// </summary>
    [Fact]
    public void Only_the_table_makes_routes()
    {
        const BindingFlags Declared =
            BindingFlags.Instance
            | BindingFlags.Static
            | BindingFlags.Public
            | BindingFlags.NonPublic
            | BindingFlags.DeclaredOnly;
        MethodBase[] makers =
        [
            Assert.Single(typeof(Route).GetConstructors()),
            typeof(Route).GetProperty(nameof(Route.Target))!.SetMethod!,
            typeof(Route).GetProperty(nameof(Route.Template))!.SetMethod!,
        ];
        var tokens = makers.Select(maker => BitConverter.GetBytes(maker.MetadataToken)).ToList();
        var found = typeof(Route)
            .Assembly.GetTypes()
            .Where(type =>
                type.GetMembers(Declared)
                    .OfType<MethodBase>()
                    .Select(method => method.GetMethodBody()?.GetILAsByteArray() ?? [])
                    .Any(code => tokens.Any(token => code.AsSpan().IndexOf(token) >= 0))
            );
        Assert.Equal(
            typeof(Routes).GetNestedTypes().Select(type => type.FullName).Order(),
            found.Select(type => type.FullName).Order()
        );
    }
}
