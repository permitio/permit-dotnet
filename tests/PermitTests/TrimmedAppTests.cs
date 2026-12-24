namespace PermitTests;

/// <summary>
/// The calls of tests/TrimmedApp in an ordinary runtime. <c>check-trimming.sh</c> makes the same
/// calls after trimming and as native code.
/// </summary>
public class TrimmedAppTests
{
    [Fact]
    public async Task Each_service_has_a_call_that_works()
    {
        var samples = Repository.PathOf("tests/PermitTests/model-samples.json");
        var problems = await ServiceCalls.FindProblemsAsync(File.ReadAllText(samples));
        Assert.True(problems.Count == 0, string.Join('\n', problems));
    }
}
