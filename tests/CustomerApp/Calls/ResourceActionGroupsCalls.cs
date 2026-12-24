using PermitSDK;
using PermitSDK.Api;

internal static class ResourceActionGroupsCalls
{
    public static async Task MakeAsync(
        ResourceActionGroupsService resourceActionGroups,
        CancellationToken stop
    )
    {
        ResourceActionGroupRead created = await resourceActionGroups.CreateAsync(
            "document",
            new ResourceActionGroupCreate { Key = "viewing", Name = "Viewing" },
            stop
        );
        await resourceActionGroups.DeleteAsync("document", "viewing", stop);
        ResourceActionGroupRead read = await resourceActionGroups.GetAsync(
            "document",
            "viewing",
            stop
        );
        IAsyncEnumerable<ResourceActionGroupRead> all = resourceActionGroups.ListAllAsync(
            "document",
            new ResourceActionGroupListOptions(),
            stop
        );
        Page<ResourceActionGroupRead> page = await resourceActionGroups.ListAsync(
            "document",
            new ResourceActionGroupListOptions(),
            stop
        );
        ResourceActionGroupRead updated = await resourceActionGroups.UpdateAsync(
            "document",
            "viewing",
            new ResourceActionGroupUpdate { Name = "Viewing" },
            stop
        );
    }
}
