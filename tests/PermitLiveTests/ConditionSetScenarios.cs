using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>User sets and resource sets, and the rules that connect them.</summary>
public class ConditionSetScenarios(LiveEnvironment live)
{
    [Fact]
    public async Task Condition_sets()
    {
        var sets = live.Permit.ConditionSets;
        var parent = await CreateUserSetAsync("set-staff", "@example.com");
        var child = await CreateUserSetAsync("set-managers", "manager@example.com");
        Assert.Equal(ConditionSetType.Userset, parent.Type);
        Assert.Equal(child.Id, (await sets.GetAsync("set-managers")).Id);
        var search = new ConditionSetListOptions
        {
            Type = ConditionSetType.Userset,
            Search = "set-staff",
        };
        AssertIs("set-staff", (await sets.ListAsync(search)).Items);
        var all = await sets.ListAllAsync(new ConditionSetListOptions { PerPage = 1 })
            .Select(set => set.Key)
            .ToListAsync();
        Assert.Contains("set-staff", all);
        Assert.Contains("set-managers", all);

        var update = new ConditionSetUpdate { Name = "Bosses", ParentId = parent.Id };
        var updated = await sets.UpdateAsync("set-managers", update);
        Assert.Equal(("Bosses", parent.Id), (updated.Name, updated.ParentId));
        AssertIs("set-staff", await sets.GetAncestorsAsync("set-managers"));
        AssertIs("set-managers", await sets.GetDescendantsAsync("set-staff"));
        await sets.DeleteAsync("set-managers");
        await WaitUntilGoneAsync("the set", () => sets.GetAsync("set-managers"));
    }

    [Fact]
    public async Task Condition_set_rules()
    {
        var document = await live.CreateResourceAsync("rule-doc", "read");
        await live.Permit.ResourceAttributes.CreateAsync(
            "rule-doc",
            new ResourceAttributeCreate { Key = "private", Type = AttributeType.Bool }
        );
        await CreateUserSetAsync("rule-staff", "@example.com");
        await live.Permit.ConditionSets.CreateAsync(
            new ConditionSetCreate
            {
                Key = "rule-public",
                Name = "Public",
                Type = ConditionSetType.Resourceset,
                ResourceId = document.Id,
                Conditions = Where("resource.private", "equals", false),
            }
        );
        var rules = live.Permit.ConditionSetRules;
        var created = await rules.CreateAsync(
            new ConditionSetRuleCreate
            {
                UserSet = "rule-staff",
                Permission = "rule-doc:read",
                ResourceSet = "rule-public",
            }
        );
        var rule = Assert.Single(created);
        Assert.Equal("rule-staff", rule.UserSet);

        var options = new ConditionSetRuleListOptions
        {
            UserSet = "rule-staff",
            Permission = "read",
            ResourceSet = "rule-public",
        };
        Assert.Equal(rule.Id, Assert.Single((await rules.ListAsync(options)).Items).Id);
        Assert.Equal(1, await rules.ListAllAsync(options).CountAsync());
        await rules.DeleteAsync(
            new ConditionSetRuleRemove
            {
                UserSet = "rule-staff",
                Permission = "rule-doc:read",
                ResourceSet = "rule-public",
            }
        );
        await WaitForAsync(
            "The end of the rule",
            () => rules.ListAsync(options),
            page => page.Items.Count == 0
        );
    }

    private static void AssertIs(string key, IEnumerable<ConditionSetRead> sets) =>
        Assert.Equal(key, Assert.Single(sets).Key);

    private static Dictionary<string, object?> Where(string attribute, string test, object value)
    {
        var condition = new Dictionary<string, object?>
        {
            [attribute] = new Dictionary<string, object?> { [test] = value },
        };
        var group = new Dictionary<string, object?> { ["allOf"] = new[] { condition } };
        return new Dictionary<string, object?> { ["allOf"] = new[] { group } };
    }

    private Task<ConditionSetRead> CreateUserSetAsync(string key, string email) =>
        live.Permit.ConditionSets.CreateAsync(
            new ConditionSetCreate
            {
                Key = key,
                Name = key,
                Type = ConditionSetType.Userset,
                Conditions = Where("user.email", "contains", email),
            }
        );
}
