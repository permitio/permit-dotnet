using PermitSDK;
using PermitSDK.Api;

internal static class ConditionSetRulesCalls
{
    public static async Task MakeAsync(
        ConditionSetRulesService conditionSetRules,
        CancellationToken stop
    )
    {
        IReadOnlyList<ConditionSetRuleRead> created = await conditionSetRules.CreateAsync(
            new ConditionSetRuleCreate
            {
                UserSet = "staff",
                Permission = "document:read",
                ResourceSet = "drafts",
            },
            stop
        );
        await conditionSetRules.DeleteAsync(
            new ConditionSetRuleRemove
            {
                UserSet = "staff",
                Permission = "document:read",
                ResourceSet = "drafts",
            },
            stop
        );
        IAsyncEnumerable<ConditionSetRuleRead> all = conditionSetRules.ListAllAsync(
            new ConditionSetRuleListOptions(),
            stop
        );
        Page<ConditionSetRuleRead> page = await conditionSetRules.ListAsync(
            new ConditionSetRuleListOptions(),
            stop
        );
    }
}
