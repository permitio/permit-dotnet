using PermitSDK;
using PermitSDK.Api;

internal static class ConditionSetsCalls
{
    public static async Task MakeAsync(ConditionSetsService conditionSets, CancellationToken stop)
    {
        var hasEmail = new Dictionary<string, object?>
        {
            ["user.email"] = new Dictionary<string, object?> { ["contains"] = "@example.com" },
        };
        ConditionSetRead created = await conditionSets.CreateAsync(
            new ConditionSetCreate
            {
                Key = "staff",
                Name = "Staff",
                Conditions = new Dictionary<string, object?> { ["allOf"] = new[] { hasEmail } },
            },
            stop
        );
        await conditionSets.DeleteAsync("staff", stop);
        IReadOnlyList<ConditionSetRead> readAncestors = await conditionSets.GetAncestorsAsync(
            "staff",
            stop
        );
        ConditionSetRead read = await conditionSets.GetAsync("staff", stop);
        IReadOnlyList<ConditionSetRead> readDescendants = await conditionSets.GetDescendantsAsync(
            "staff",
            stop
        );
        IAsyncEnumerable<ConditionSetRead> all = conditionSets.ListAllAsync(
            new ConditionSetListOptions(),
            stop
        );
        Page<ConditionSetRead> page = await conditionSets.ListAsync(
            new ConditionSetListOptions(),
            stop
        );
        ConditionSetRead updated = await conditionSets.UpdateAsync(
            "staff",
            new ConditionSetUpdate { Name = "Staff" },
            stop
        );
    }
}
