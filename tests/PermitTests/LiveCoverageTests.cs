using System.Reflection;
using System.Text.RegularExpressions;

namespace PermitTests;

/// <summary>
/// A scenario of tests/PermitLiveTests calls each public method that sends a request, or
/// local-only.txt says why none can.
/// </summary>
public partial class LiveCoverageTests
{
    private const string Folder = "tests/PermitLiveTests";

    private static readonly Assembly Scenarios = Assembly.LoadFrom(PathOfScenarios());

    private static readonly string[] Listed =
    [
        .. File.ReadLines(Repository.PathOf($"{Folder}/local-only.txt"))
            .Where(line => line.Length > 0 && !line.StartsWith('#')),
    ];

    private static readonly MethodInfo[] WithoutScenario =
    [
        .. CompletenessTests.Requests.Intersect(SdkMethods.NotCalledBy(Scenarios)),
    ];

    [Fact]
    public void Every_method_has_a_scenario_or_a_reason()
    {
        Assert.NotEmpty(CompletenessTests.Requests.Except(WithoutScenario));
        CompletenessTests.AssertNone(
            $"has no scenario, and {Folder}/local-only.txt does not list it",
            WithoutScenario.ExceptBy(Listed.Select(NameOf), CompletenessTests.NameOf)
        );
    }

    [Fact]
    public void The_list_has_only_methods_without_a_scenario() =>
        Assert.Empty(
            Listed.Select(NameOf).Except(WithoutScenario.Select(CompletenessTests.NameOf))
        );

    [Fact]
    public void Each_line_of_the_list_has_a_reason_and_a_phase_of_the_harness()
    {
        Assert.All(Listed, line => Assert.Matches(Line(), line));
        Assert.Equal(Listed.Order(StringComparer.Ordinal), Listed);
        Assert.Equal(Listed.Select(NameOf).Distinct(), Listed.Select(NameOf));
    }

    /// <summary>
    /// They need an environment and a key, which nobody has who tests the solution.
    /// </summary>
    [Fact]
    public void A_test_run_of_the_solution_leaves_the_scenarios_out() =>
        Assert.DoesNotContain(Scenarios.GetCustomAttributes<AssemblyMetadataAttribute>(), data =>
            data.Key == "Microsoft.Testing.Platform.Application"
        );

    private static string NameOf(string line) => line.Split(' ')[0];

    private static string PathOfScenarios()
    {
        // tests/PermitTests/bin/<configuration>/<framework>
        var configuration = Path.GetFileName(
            Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory))
        );
        return Repository.PathOf($"{Folder}/bin/{configuration}/net10.0/PermitLiveTests.dll");
    }

    [GeneratedRegex(@"^\w+\.\w+Async (org-key|account-level-write) [a-z_]+\.[a-z_]+$")]
    private static partial Regex Line();
}
