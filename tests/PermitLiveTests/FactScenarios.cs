using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>Resource instances and the relationships between them.</summary>
public class FactScenarios(LiveEnvironment live)
{
    [Fact]
    public async Task Resource_instances()
    {
        await live.CreateResourceAsync("inst-doc", "read");
        await live.CreateTenantAsync("inst-tenant");
        var instances = live.Permit.ResourceInstances;
        // A number that a double cannot hold.
        const long Big = 9_007_199_254_740_993;
        var budget = Instance("budget") with
        {
            Attributes = new Dictionary<string, object?> { ["size"] = Big },
        };
        var created = await instances.CreateAsync(budget);
        Assert.Equal("inst-tenant", created.Tenant);
        var read = await instances.GetAsync("inst-doc:budget");
        Assert.Equal(created.Id, read.Id);
        Assert.Equal(Big, read.Attributes?["size"].GetInt64());
        Assert.Equal(created.Id, (await instances.GetAsync(created.Id)).Id);
        var draft = new Dictionary<string, object?> { ["draft"] = true };
        var updated = await instances.UpdateAsync(
            "inst-doc:budget",
            new ResourceInstanceUpdate { Attributes = draft }
        );
        Assert.True(updated.Attributes?["draft"].GetBoolean());

        await instances.BulkReplaceAsync([Instance("plan"), Instance("memo")]);
        var options = new ResourceInstanceListOptions
        {
            Tenant = "inst-tenant",
            Resource = "inst-doc",
        };
        string[] three = ["budget", "plan", "memo"];
        await WaitForAsync(
            "The list of three instances",
            async () => [.. (await instances.ListAsync(options)).Items.Select(item => item.Key)],
            three
        );
        var paged = options with { PerPage = 1 };
        var all = await instances.ListAllAsync(paged).Select(item => item.Key).ToListAsync();
        Assert.Equal(three.Order(), all.Order());
        Assert.Single((await instances.ListDetailedAsync(paged)).Items);
        Assert.Equal(3, await instances.ListAllDetailedAsync(paged).CountAsync());

        await instances.BulkDeleteAsync(["inst-doc:plan", "inst-doc:memo"]);
        await WaitUntilGoneAsync("the plan", () => instances.GetAsync("inst-doc:plan"));
        await instances.DeleteAsync("inst-doc:budget");
        await WaitUntilGoneAsync("the budget", () => instances.GetAsync("inst-doc:budget"));
    }

    [Fact]
    public async Task Relationship_tuples()
    {
        await live.CreateResourceAsync("tuple-folder", "read");
        await live.CreateResourceAsync("tuple-doc", "read");
        await live.CreateParentRelationAsync("tuple-doc", "tuple-folder");
        await live.CreateTenantAsync("tuple-tenant");
        await live.CreateInstanceAsync("tuple-folder", "finance", "tuple-tenant");
        foreach (var document in new[] { "one", "two", "three" })
        {
            await live.CreateInstanceAsync("tuple-doc", document, "tuple-tenant");
        }
        var tuples = live.Permit.RelationshipTuples;
        var options = new RelationshipTupleListOptions { Subject = "tuple-folder:finance" };
        Assert.Empty((await tuples.ListAsync(options)).Items);

        var created = await tuples.CreateAsync(Tuple("one"));
        Assert.Equal("tuple-doc:one", created.ObjectKey);
        Assert.Equal("tuple-tenant", created.Tenant);
        await tuples.BulkCreateAsync([Tuple("two"), Tuple("three")]);
        await WaitForAsync(
            "The list of three tuples",
            () => tuples.ListAsync(options),
            page => page.Items.Count == 3
        );
        var paged = options with { PerPage = 1 };
        Assert.Equal(3, await tuples.ListAllAsync(paged).CountAsync());
        var detailed = await tuples.ListDetailedAsync(paged);
        Assert.Equal("parent", Assert.Single(detailed.Items).Relation);
        Assert.Equal(3, await tuples.ListAllDetailedAsync(paged).CountAsync());

        await tuples.DeleteAsync(Deleted("one"));
        await tuples.BulkDeleteAsync([Deleted("two"), Deleted("three")]);
        await WaitForAsync(
            "The end of the tuples",
            () => tuples.ListAsync(options),
            page => page.Items.Count == 0
        );
    }

    private static ResourceInstanceCreate Instance(string key) =>
        new()
        {
            Resource = "inst-doc",
            Key = key,
            Tenant = "inst-tenant",
        };

    private static RelationshipTupleCreate Tuple(string document) =>
        new()
        {
            Subject = "tuple-folder:finance",
            Relation = "parent",
            ObjectKey = $"tuple-doc:{document}",
        };

    private static RelationshipTupleDelete Deleted(string document) =>
        new()
        {
            Subject = "tuple-folder:finance",
            Relation = "parent",
            ObjectKey = $"tuple-doc:{document}",
        };
}
