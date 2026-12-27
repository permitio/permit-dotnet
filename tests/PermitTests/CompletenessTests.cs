using System.Reflection;
using System.Text.Json.Nodes;
using PermitSDK;

namespace PermitTests;

/// <summary>
/// What every public method of the client and its services has. The methods come from the compiled
/// SDK, so a new one counts at once.
/// </summary>
/// <remarks>
/// xunit runs a collection that is not parallel after all others. So these tests see what a whole
/// run sent, and <see cref="Every_method_has_a_wire_test"/> fails when it runs alone.
/// </remarks>
[CollectionDefinition(nameof(CompletenessTests), DisableParallelization = true)]
[Collection(nameof(CompletenessTests))]
public class CompletenessTests
{
    private static readonly MethodInfo[] Methods =
    [
        .. SdkMethods.All.Where(method =>
            method.DeclaringType == typeof(Permit)
            || method.DeclaringType!.Name.EndsWith("Service", StringComparison.Ordinal)
        ),
    ];

    /// <summary>The methods that send a request.</summary>
    internal static IEnumerable<MethodInfo> Requests => Methods.Where(IsAsynchronous);

    [Fact]
    public void Every_method_is_in_the_list_of_methods() =>
        AssertNone(
            "is not in api-specs/methods.json",
            Methods.Where(method => !MethodListTests.Operations.ContainsKey(NameOf(method)))
        );

    [Fact]
    public void Every_method_can_be_replaced_by_a_test_double() =>
        AssertNone(
            "is not virtual",
            Methods.Where(method =>
                !method.IsStatic
                && method.Name != nameof(IDisposable.Dispose)
                && (!method.IsVirtual || method.IsFinal)
            )
        );

    [Fact]
    public void Every_asynchronous_method_ends_with_an_optional_cancellation_token() =>
        AssertNone(
            "does not end with an optional CancellationToken",
            Methods.Where(method =>
                IsAsynchronous(method)
                && !(
                    method.GetParameters().LastOrDefault() is { HasDefaultValue: true } last
                    && last.ParameterType == typeof(CancellationToken)
                )
            )
        );

    /// <summary>
    /// A test calls the method itself, and a client got a good reply to the operation of the
    /// method. The tests for all methods together don't count: they call by reflection, and their
    /// servers answer with errors.
    /// </summary>
    [Fact]
    public void Every_method_has_a_wire_test()
    {
        AssertNone(
            "is not called by a test",
            SdkMethods.NotCalledBy(typeof(CompletenessTests).Assembly)
        );
        AssertNone(
            "got no good reply in a test with a client of Calls.ClientOf",
            Methods.Where(method => IsAsynchronous(method) && RepliesTo(method) == 0)
        );
        AssertNone(
            "has no test in which a client reads a second page",
            Methods.Where(method => IsIterator(method) && RepliesTo(method) == 1)
        );
    }

    /// <summary><c>rules.json</c> lists how the SDK behaves, and the tests that prove it.</summary>
    [Fact]
    public void Every_rule_names_its_tests()
    {
        var rules = JsonNode
            .Parse(File.ReadAllText(Repository.PathOf("tests/PermitTests/rules.json")))!
            .AsArray();
        Assert.Equal(
            Enumerable.Range(1, 55).Select(number => FormattableString.Invariant($"B{number}")),
            rules.Select(rule => (string?)rule!["id"])
        );
        Assert.All(rules, rule =>
        {
            Assert.False(string.IsNullOrWhiteSpace((string?)rule!["rule"]));
            var tests = rule["tests"]!.AsArray().Select(test => (string)test!).ToList();
            Assert.NotEmpty(tests);
            Assert.Distinct(tests);
            Assert.All(tests, test => Assert.True(IsTest(test), $"{test} is not a test."));
        });
    }

    /// <summary>
    /// The mutation run leaves out two tests that always fail there, and the tests of speed, which
    /// can fail there. With a wrong text in its filter, or another name of a test, they would run
    /// and make each planted mistake count as found.
    /// </summary>
    [Fact]
    public void The_mutation_run_leaves_out_tests_that_exist_and_each_test_of_speed()
    {
        const string LeaveOut = "FullyQualifiedName!~";
        var settings = JsonNode.Parse(
            File.ReadAllText(Repository.PathOf("tests/PermitTests/stryker-config.json"))
        )!;
        var filter = (string)settings["stryker-config"]!["test-case-filter"]!;
        var tests = typeof(CompletenessTests)
            .Assembly.GetTypes()
            .SelectMany(type => type.GetMethods())
            .Where(method => method.IsDefined(typeof(FactAttribute)))
            .Select(method => $"{method.DeclaringType}.{method.Name}")
            .ToList();
        var conditions = filter.Split('&');
        Assert.All(conditions, condition =>
            Assert.StartsWith(LeaveOut, condition, StringComparison.Ordinal)
        );
        var parts = conditions.Select(condition => condition[LeaveOut.Length..]).ToList();
        Assert.All(parts, part =>
            Assert.Contains(tests, test => test.Contains(part, StringComparison.Ordinal))
        );
        var ofSpeed = tests.Where(test =>
            test.StartsWith($"{typeof(SpeedTests)}.", StringComparison.Ordinal)
        );
        Assert.All(ofSpeed, test =>
            Assert.Contains(parts, part => test.Contains(part, StringComparison.Ordinal))
        );
    }

    private static bool IsTest(string name)
    {
        var names = name.Split('.');
        return names.Length == 2
            && typeof(CompletenessTests)
                .Assembly.GetType($"{nameof(PermitTests)}.{names[0]}")
                ?.GetMethod(names[1])
                ?.IsDefined(typeof(FactAttribute)) == true;
    }

    /// <summary>Returns the most good replies that one client got to the operation.</summary>
    private static int RepliesTo(MethodInfo method) =>
        MethodListTests.Operations.GetValueOrDefault(NameOf(method)) is { } operation
            ? SentCalls.MostOfOneClient.GetValueOrDefault(operation)
            : 0;

    private static bool IsAsynchronous(MethodInfo method) =>
        typeof(Task).IsAssignableFrom(method.ReturnType) || IsIterator(method);

    private static bool IsIterator(MethodInfo method) =>
        method.ReturnType.Name == typeof(IAsyncEnumerable<>).Name;

    /// <summary>Returns the name in <c>methods.json</c>.</summary>
    internal static string NameOf(MethodInfo method) =>
        method.DeclaringType == typeof(Permit)
            ? $"{nameof(Permit)}.{method.Name}"
            : $"{method.DeclaringType!.Name[..^"Service".Length]}.{method.Name}";

    internal static void AssertNone(string mistake, IEnumerable<MethodInfo> methods)
    {
        var lines = methods.Select(method => $"{SdkMethods.TextOf(method)} {mistake}").ToList();
        Assert.True(lines.Count == 0, string.Join('\n', lines));
    }
}
