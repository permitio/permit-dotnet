using System.Reflection;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>The names in api-specs and in the generated routes are public methods.</summary>
public class MethodListTests
{
    private const string Client = "Permit";

    private static readonly Listed[] Methods =
    [
        .. JsonNode.Parse(File.ReadAllText(Repository.PathOf("api-specs/methods.json")))![
            "methods"
        ]!
            .AsArray()
            .Select(row => new Listed(
                (string)row!["service"]!,
                (string)row["method"]!,
                (string?)row["route"]
            )),
    ];

    private static readonly Route[] AllRoutes =
    [
        .. typeof(Routes)
            .GetNestedTypes()
            .SelectMany(service => service.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Select(field => (Route)field.GetValue(null)!),
    ];

    /// <summary>The methods that only the PDP container serves.</summary>
    public static TheoryData<string> ContainerOnly =>
        [.. AllRoutes.Where(route => route.IsContainerOnly).Select(route => route.Operation)];

    /// <summary>
    /// The operation that each listed method sends, by a name such as <c>Users.GetAsync</c>. It is
    /// null for a method that sends nothing.
    /// </summary>
    internal static IReadOnlyDictionary<string, string?> Operations { get; } =
        Methods.ToDictionary(
            method => $"{method.Service}.{method.Name}",
            method => method.Route is null ? null : RouteTests.Sent[method.Route].Operation
        );

    /// <summary>Returns the methods that <c>methods.json</c> lists for a route.</summary>
    public static IEnumerable<string> MethodsOf(string route) =>
        Methods
            .Where(method => method.Service == Client && method.Route == route)
            .Select(method => method.Name);

    [Fact]
    public void Every_listed_method_is_public()
    {
        Assert.NotEmpty(Methods);
        Assert.All(Methods, method => Assert.True(IsPublic(method)));
    }

    [Fact]
    public void Every_generated_route_is_a_listed_method()
    {
        var listed = Methods.Select(method =>
            method.Service == Client ? method.Name : $"{method.Service}.{method.Name}"
        );
        Assert.NotEmpty(AllRoutes);
        Assert.Empty(AllRoutes.Select(route => route.Operation).Except(listed));
    }

    [Theory]
    [MemberData(nameof(ContainerOnly))]
    public void The_help_text_says_that_only_the_container_serves_a_call(string operation)
    {
        var file = Path.ChangeExtension(typeof(Permit).Assembly.Location, ".xml");
        var help = XDocument
            .Load(file)
            .Descendants("member")
            .Single(member =>
                member
                    .Attribute("name")!
                    .Value.StartsWith($"M:PermitSDK.Permit.{operation}(", StringComparison.Ordinal)
            );
        var text = string.Join(
            ' ',
            help.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );
        Assert.Contains("Only the PDP container serves this call.", text, StringComparison.Ordinal);
    }

    private static Type? TypeOf(string service) =>
        service == Client ? typeof(Permit) : typeof(Permit).GetProperty(service)?.PropertyType;

    private static bool IsPublic(Listed method) =>
        TypeOf(method.Service)?.GetMethods().Any(found => found.Name == method.Name) == true;

    private sealed record Listed(string Service, string Name, string? Route);
}
