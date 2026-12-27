using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>The AuthZEN API, which the PDP container and the cloud PDP both serve.</summary>
public class AuthZenScenarios(LiveEnvironment live)
{
    private static readonly Dictionary<string, object?> Context = new() { ["from"] = "test" };

    private static readonly AuthZenSubject TheOwner = new("user", Owner);

    private static readonly AuthZenResource Document = new("report")
    {
        Id = "doc-1",
        Tenant = TenantA,
    };

    [Fact]
    public async Task Names_its_addresses()
    {
        var metadata = await live.Permit.AuthZen.GetMetadataAsync();
        Assert.EndsWith(
            "/access/v1/evaluation",
            metadata.AccessEvaluationEndpoint,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public async Task Evaluates_one_question_and_several()
    {
        await live.ReportsAsync();
        var reports = new AuthZenResource("report") { Tenant = TenantA };
        var ofMember = new AuthZenEvaluation(new("user", Member), "read", reports);
        var ofStranger = new AuthZenEvaluation(new("user", Stranger), "read", reports);
        var ofOwner = new AuthZenEvaluation(TheOwner, "write", Document) { Context = Context };
        var authZen = live.Permit.AuthZen;
        Assert.True((await authZen.EvaluateAsync(ofMember)).Decision);
        Assert.False((await authZen.EvaluateAsync(ofStranger)).Decision);
        var several = await authZen.BulkEvaluateAsync([ofMember, ofStranger, ofOwner]);
        Assert.Equal([true, false, true], several.Select(answer => answer.Decision));
    }

    /// <summary>The PDP can get the data of the searches later than that of a check.</summary>
    [Fact]
    public async Task Searches_subjects_resources_and_actions()
    {
        await live.ReportsAsync();
        var authZen = live.Permit.AuthZen;
        foreach (var context in new[] { null, Context })
        {
            await WaitForAsync(
                "The subjects",
                async () =>
                {
                    var found = await authZen.SearchSubjectsAsync(
                        "user",
                        "read",
                        Document,
                        context
                    );
                    return [.. found.Select(subject => subject.Id)];
                },
                Member,
                Owner
            );
            await WaitForAsync(
                "The resources",
                async () =>
                {
                    var found = await authZen.SearchResourcesAsync(
                        TheOwner,
                        "read",
                        "report",
                        context
                    );
                    return [.. found.Select(resource => $"{resource.Type}:{resource.Id}")];
                },
                "report:doc-1"
            );
            await WaitForAsync(
                "The actions",
                () => authZen.SearchActionsAsync(TheOwner, new("report"), context),
                "report:read",
                "report:write"
            );
        }
    }
}
