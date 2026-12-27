using System.Reflection;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

/// <summary>
/// What every public method of every service does. It finds them by reflection, so a new service
/// needs no change here.
/// </summary>
public class ServiceTests
{
    private const BindingFlags Declared =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;

    private static readonly Dictionary<string, PropertyInfo> Services = typeof(Permit)
        .GetProperties()
        .Where(property => property.PropertyType.Name == $"{property.Name}Service")
        .ToDictionary(property => property.Name);

    private static readonly Dictionary<string, MethodInfo> AllMethods = Services
        .Values.SelectMany(service => service.PropertyType.GetMethods(Declared))
        .ToDictionary(NameOf);

    private static readonly JsonNode Paths = JsonNode.Parse(
        File.ReadAllText(Repository.PathOf("api-specs/control-plane.json"))
    )!["paths"]!;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    /// <summary>The methods that send a request. The others return a view of the service.</summary>
    public static TheoryData<string> Methods =>
        [
            .. AllMethods
                .Where(method => method.Value.ReturnType != method.Value.DeclaringType)
                .Select(method => method.Key),
        ];

    public static TheoryData<string> MethodsAndViews => [.. AllMethods.Keys];

    /// <summary>The methods that read a list with filters.</summary>
    public static TheoryData<string> Filtered =>
        [
            .. AllMethods
                .Where(method => FilterTypeOf(method.Value) is not null)
                .Select(method => method.Key),
        ];

    /// <summary>The methods that the PDP can wait for.</summary>
    public static TheoryData<string> Waiting =>
        [
            .. RouteTests
                .Sent.Values.Where(route => route.OnPdp is not null)
                .Select(route => route.Operation),
        ];

    /// <summary>The methods that send a DELETE.</summary>
    public static TheoryData<string> Deletes =>
        [
            .. RouteTests
                .Sent.Values.Where(route => route.Method == HttpMethod.Delete)
                .Select(route => route.Operation)
                .Where(AllMethods.ContainsKey)
                .Distinct(),
        ];

    [Fact]
    public void Every_service_type_has_its_property()
    {
        var types = typeof(Permit)
            .Assembly.GetExportedTypes()
            .Where(type => type.Name.EndsWith("Service", StringComparison.Ordinal));
        Assert.Equal(
            types.Order(Comparer<Type>.Create(ByName)),
            Services
                .Values.Select(service => service.PropertyType)
                .Order(Comparer<Type>.Create(ByName))
        );
    }

    [Fact]
    public void A_test_double_can_replace_every_service()
    {
        foreach (var service in Services.Values)
        {
            Assert.True(service.GetMethod!.IsVirtual, $"permit.{service.Name} is not virtual");
            var constructor = service.PropertyType.GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                []
            );
            Assert.True(
                constructor?.IsFamily == true && !service.PropertyType.IsSealed,
                $"{service.PropertyType.Name} has no protected constructor without arguments"
            );
        }
    }

    /// <summary>
    /// A test double overrides only the methods that the tested code calls. The exception of
    /// another one says which method is missing.
    /// </summary>
    [Theory]
    [MemberData(nameof(MethodsAndViews))]
    public async Task Throws_in_a_test_double_that_does_not_override_it(string method)
    {
        var service = Activator.CreateInstance(AllMethods[method].DeclaringType!, nonPublic: true);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            RunAsync(service, method, Stop)
        );
        Assert.Matches(
            $@"^(\w+\.)?{method.Split('.')[1]} has no result in this test double\.",
            error.Message
        );
    }

    /// <summary>
    /// The exception names the operation that the method really sent, which is the one of its route
    /// in <c>methods.json</c>. One method names itself, because another service has its route.
    /// </summary>
    [Theory]
    [MemberData(nameof(Methods))]
    public async Task Sends_its_own_operation(string method)
    {
        using var server = new RawServer(RawServer.Status(401));
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<PermitUnauthorizedException>(() =>
            RunAsync(ServiceOf(permit, method), method, Stop)
        );
        var namesItself = method == $"Users.{nameof(UsersService.ListAllAssignedRolesAsync)}";
        Assert.Equal(namesItself ? method : MethodListTests.Operations[method], error.Operation);
        Assert.Single(server.Requests);
    }

    [Theory]
    [MemberData(nameof(Methods))]
    public async Task Sends_nothing_once_it_is_cancelled(string method)
    {
        using var server = new RawServer(RawServer.Status(401));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            RunAsync(ServiceOf(permit, method), method, new CancellationToken(true))
        );
        Assert.Equal(0, server.Connections);
    }

    /// <summary>
    /// A filter with a wrong name would be lost, and the list have too many items.
    /// </summary>
    [Theory]
    [MemberData(nameof(Filtered))]
    public async Task Sends_each_filter_under_a_name_of_its_own_in_the_spec(string method)
    {
        using var server = new RawServer(RawServer.Status(401));
        using var permit = Calls.ClientOf(server);
        var known = ParametersOf(method);
        var queries = new List<string>();
        var type = FilterTypeOf(AllMethods[method])!;
        foreach (var (filter, options) in ListOptionsTests.WithOneFilter(type))
        {
            await Assert.ThrowsAsync<PermitUnauthorizedException>(() =>
                RunAsync(ServiceOf(permit, method), method, Stop, options)
            );
            var query = server.Requests[^1].Line.Split('?', ' ')[2];
            var names = query.Split('&').Select(parameter => parameter.Split('=')[0]);
            var added = names.Except(["page", "per_page"]).ToList();
            // The detailed lists always have a total count, and no parameter for it.
            var isAlwaysThere =
                filter == nameof(RoleListOptions.IncludeTotalCount)
                && method.Contains("Detailed", StringComparison.Ordinal);
            Assert.True(isAlwaysThere == (added.Count == 0), $"{filter}: {query}");
            Assert.All(added, name => Assert.True(known.Contains(name), $"{filter}: {name}"));
            queries.Add(query);
        }
        Assert.Distinct(queries);
    }

    /// <summary>
    /// A service with a write that the PDP can wait for has a view that waits. The view refuses
    /// all other methods.
    /// </summary>
    [Theory]
    [MemberData(nameof(Methods))]
    public async Task Waits_for_the_pdp_or_is_refused_in_a_waiting_view(string method)
    {
        var canWait = RouteTests.Sent.Values.Any(route =>
            route.Operation == method && route.OnPdp is not null
        );
        var view = AllMethods[method].DeclaringType!.GetMethod("WithWaitForSync");
        if (view is null)
        {
            Assert.False(canWait, "The service has no WithWaitForSync.");
            return;
        }
        using var server = new RawServer(RawServer.Status(401));
        using var permit = Calls.ClientOf(server, factsViaPdp: true);
        var service = view.Invoke(
            ServiceOf(permit, method),
            [TimeSpan.FromSeconds(3), SyncPolicy.Fail]
        );
        if (!canWait)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                RunAsync(service, method, Stop)
            );
            Assert.Equal(0, server.Connections);
            return;
        }
        var error = await Assert.ThrowsAsync<PermitUnauthorizedException>(() =>
            RunAsync(service, method, Stop)
        );
        Assert.Equal(method, error.Operation);
        var request = Assert.Single(server.Requests);
        Assert.Contains(" /facts/", request.Line, StringComparison.Ordinal);
        Assert.Equal("3", request.Header("X-Wait-Timeout"));
        Assert.Equal("fail", request.Header("X-Timeout-Policy"));
    }

    /// <summary>
    /// A waiting view can be the origin of another one, whose policy is not its own.
    /// </summary>
    [Theory]
    [MemberData(nameof(Waiting))]
    public async Task Waits_with_the_policy_of_the_options_unless_its_view_has_one(string method)
    {
        using var server = new RawServer(RawServer.Status(401));
        using var permit = Calls.ClientOf(server, options =>
        {
            (options.Project, options.Environment) = (null, null);
            options.FactsViaPdp = true;
            options.WaitForSync = TimeSpan.FromSeconds(10);
            options.SyncPolicy = SyncPolicy.Fail;
        });
        var withWait = AllMethods[method].DeclaringType!.GetMethod("WithWaitForSync")!;
        var view = withWait.Invoke(
            ServiceOf(permit, method),
            [TimeSpan.FromSeconds(3), SyncPolicy.Ignore]
        );
        var viewOfView = withWait.Invoke(view, [TimeSpan.FromSeconds(5), null]);
        foreach (var service in new[] { view, viewOfView })
        {
            await Assert.ThrowsAsync<PermitUnauthorizedException>(() =>
                RunAsync(service, method, Stop)
            );
        }
        Assert.Equal(
            [("3", "ignore"), ("5", "fail")],
            server.Requests.Select(request =>
                (request.Header("X-Wait-Timeout"), request.Header("X-Timeout-Policy"))
            )
        );
    }

    /// <summary>
    /// Status 404 can mean that an earlier attempt of the call deleted the object. The client
    /// counts that as done only for a DELETE without a body, so only its help text may say so.
    /// </summary>
    [Theory]
    [MemberData(nameof(Deletes))]
    public async Task Says_whether_it_throws_after_an_own_attempt_deleted_the_object(string method)
    {
        using var server = new RawServer(
            RawServer.Status(503, "", "Retry-After: 0"),
            RawServer.Status(404, """{"error_code": "NOT_FOUND"}""")
        );
        using var permit = Calls.ClientOf(server);
        var error = await Record.ExceptionAsync(() =>
            RunAsync(ServiceOf(permit, method), method, Stop)
        );
        Assert.Equal(2, server.Requests.Count);
        Assert.True(error is null or PermitNotFoundException, $"{error}");
        var saysThatItDoesNot = NotFoundTextOf(method)
            .Contains("unless an earlier attempt of this call", StringComparison.Ordinal);
        Assert.Equal(error is null, saysThatItDoesNot);
    }

    /// <summary>Returns the type of the options with the filters of a list, or null.</summary>
    private static Type? FilterTypeOf(MethodInfo method) =>
        method
            .GetParameters()
            .Select(parameter => parameter.ParameterType)
            .SingleOrDefault(type => type.IsSubclassOf(typeof(ListOptions)));

    /// <summary>
    /// Returns the query parameters that the spec has for a list, and one for an attribute. The
    /// spec does not list those, because their names are the ones of the attributes.
    /// </summary>
    private static HashSet<string> ParametersOf(string method)
    {
        var operation = MethodListTests.Operations[method];
        var route = RouteTests.Sent.Values.Single(route => route.Operation == operation);
        var parameters = Paths[route.Template]!["get"]!["parameters"]!.AsArray();
        return
        [
            "attr_owner",
            .. parameters
                .Where(parameter => (string?)parameter!["in"] == "query")
                .Select(parameter => (string)parameter!["name"]!),
        ];
    }

    /// <summary>Returns the help text about a missing object, on one line.</summary>
    private static string NotFoundTextOf(string method)
    {
        var names = method.Split('.');
        var start = $"M:PermitSDK.{names[0]}Service.{names[1]}(";
        var texts = XDocument
            .Load(Path.Combine(AppContext.BaseDirectory, "Permit.xml"))
            .Descendants("member")
            .Single(member =>
                member.Attribute("name")!.Value.StartsWith(start, StringComparison.Ordinal)
            )
            .Elements("exception")
            .Where(error =>
                error.Attribute("cref")!.Value == $"T:{typeof(PermitNotFoundException).FullName}"
            )
            .Select(error => error.Value);
        return string.Join(
            ' ',
            string.Concat(texts).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );
    }

    private static int ByName(Type? one, Type? other) =>
        string.CompareOrdinal(one?.Name, other?.Name);

    private static string NameOf(MethodInfo method) =>
        $"{method.DeclaringType!.Name[..^"Service".Length]}.{method.Name}";

    internal static object? ServiceOf(Permit permit, string method) =>
        Services[method.Split('.')[0]].GetValue(permit);

    /// <summary>Calls a method with a value for each argument that it requires.</summary>
    internal static async Task RunAsync(
        object? service,
        string name,
        CancellationToken stop,
        ListOptions? options = null
    )
    {
        var method = AllMethods[name];
        var arguments = method
            .GetParameters()
            .Select(parameter =>
                parameter.ParameterType.IsInstanceOfType(options)
                    ? options
                    : ValueFor(parameter, stop)
            );
        var result = method.Invoke(
            service,
            BindingFlags.DoNotWrapExceptions,
            null,
            [.. arguments],
            null
        );
        if (result is Task task)
        {
            await task;
            return;
        }
        var item = method.ReturnType.GetGenericArguments()[0];
        await (Task)
            typeof(ServiceTests)
                .GetMethod(nameof(ReadAllAsync), BindingFlags.Static | BindingFlags.NonPublic)!
                .MakeGenericMethod(item)
                .Invoke(null, [result])!;
    }

    private static async Task ReadAllAsync<T>(IAsyncEnumerable<T> items)
    {
        await foreach (var _ in items) { }
    }

    private static object? ValueFor(ParameterInfo parameter, CancellationToken stop)
    {
        if (parameter.ParameterType == typeof(CancellationToken))
        {
            return stop;
        }
        return parameter.HasDefaultValue
            ? parameter.DefaultValue
            : ValueOf(parameter.ParameterType);
    }

    private static object ValueOf(Type type)
    {
        if (type == typeof(string))
        {
            return "k";
        }
        if (type == typeof(Secret))
        {
            return new Secret("k");
        }
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
        {
            var item = type.GetGenericArguments()[0];
            var list = Array.CreateInstance(item, 1);
            list.SetValue(ValueOf(item), 0);
            return list;
        }
        if (type == typeof(TimeSpan))
        {
            return TimeSpan.FromSeconds(1);
        }
        if (type == typeof(AuthZenSubject))
        {
            return new AuthZenSubject("user", "k");
        }
        if (type == typeof(AuthZenResource))
        {
            return new AuthZenResource("k");
        }
        if (type == typeof(AuthZenEvaluation))
        {
            return new AuthZenEvaluation(new("user", "k"), "k", new("k"));
        }
        return ModelSample.All.TryGetValue(type.Name, out var sample)
            ? sample.Create(RequiredOf(sample))
            : throw new NotSupportedException($"Add a value for a {type} to {nameof(ValueOf)}.");
    }

    /// <summary>
    /// Returns only the fields that a model must have. A method can refuse some of the others, such
    /// as a role in an approval.
    /// </summary>
    private static JsonObject RequiredOf(ModelSample sample) =>
        new(
            sample
                .Json.Where(field => sample.Required.Contains(field.Key))
                .Select(field => KeyValuePair.Create(field.Key, field.Value?.DeepClone()))
        );
}
