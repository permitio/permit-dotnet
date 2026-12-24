using PermitSDK;
using PermitSDK.Api;

internal static class ElementsConfigsCalls
{
    public static async Task MakeAsync(
        ElementsConfigsService elementsConfigs,
        CancellationToken stop
    )
    {
        Dictionary<string, object?> settings = [];
        Dictionary<string, IReadOnlyList<string>> levels = new() { ["LEVEL_1"] = ["admin"] };
        ElementsConfigRead created = await elementsConfigs.CreateAsync(
            new ElementsConfigCreate
            {
                Key = "requests",
                Name = "Requests",
                ElementsType = ElementsType.ApprovalFlow,
                Settings = settings,
                RolesToLevels = levels,
            },
            stop
        );
        await elementsConfigs.DeleteAsync("requests", stop);
        ElementsConfigRead read = await elementsConfigs.GetAsync("requests", stop);
        IAsyncEnumerable<ElementsConfigRead> all = elementsConfigs.ListAllAsync(
            new ListOptions(),
            stop
        );
        Page<ElementsConfigRead> page = await elementsConfigs.ListAsync(new ListOptions(), stop);
        ElementsConfigRead updated = await elementsConfigs.UpdateAsync(
            "requests",
            new ElementsConfigUpdate { RolesToLevels = levels },
            stop
        );
    }
}
