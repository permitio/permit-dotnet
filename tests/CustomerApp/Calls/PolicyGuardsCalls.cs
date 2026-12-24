using PermitSDK;
using PermitSDK.Api;

internal static class PolicyGuardsCalls
{
    public static async Task MakeAsync(PolicyGuardsService policyGuards, CancellationToken stop)
    {
        TaskResultPolicyGuardScopeRead associatedProject = await policyGuards.AssociateProjectAsync(
            "baseline",
            new PolicyGuardScopeAssociate { ProjectId = "5f2d" },
            TimeSpan.FromSeconds(10),
            stop
        );
        TaskResultPolicyGuardScopeRead createdRule = await policyGuards.CreateRuleAsync(
            "baseline",
            new PolicyGuardRuleCreate
            {
                ResourceKey = "document",
                ActionKey = "read",
                IsAllowed = true,
            },
            TimeSpan.FromSeconds(10),
            stop
        );
        PolicyGuardScopeRead createdScope = await policyGuards.CreateScopeAsync(
            new PolicyGuardScopeCreate { Key = "baseline" },
            stop
        );
        await policyGuards.DeleteRuleAsync(
            "baseline",
            new PolicyGuardRuleItem { ResourceKey = "document", ActionKey = "read" },
            stop
        );
        await policyGuards.DeleteScopeAsync("baseline", stop);
        await policyGuards.DisassociateProjectAsync(
            "baseline",
            new PolicyGuardScopeAssociate { ProjectId = "5f2d" },
            stop
        );
        PolicyGuardScopeRead readScope = await policyGuards.GetScopeAsync("baseline", stop);
        IAsyncEnumerable<PolicyGuardRuleRead> allRules = policyGuards.ListAllRulesAsync(
            "baseline",
            new ListOptions(),
            stop
        );
        IAsyncEnumerable<PolicyGuardScopeRead> allScopes = policyGuards.ListAllScopesAsync(
            new ListOptions(),
            stop
        );
        Page<PolicyGuardRuleRead> pageOfRules = await policyGuards.ListRulesAsync(
            "baseline",
            new ListOptions(),
            stop
        );
        Page<PolicyGuardScopeRead> pageOfScopes = await policyGuards.ListScopesAsync(
            new ListOptions(),
            stop
        );
    }
}
