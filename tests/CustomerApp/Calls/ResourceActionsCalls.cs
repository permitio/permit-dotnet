using PermitSDK;
using PermitSDK.Api;

internal static class ResourceActionsCalls
{
    public static async Task MakeAsync(
        ResourceActionsService resourceActions,
        CancellationToken stop
    )
    {
        ResourceActionRead created = await resourceActions.CreateAsync(
            "document",
            new ResourceActionCreate { Key = "read", Name = "Read" },
            stop
        );
        await resourceActions.DeleteAsync("document", "read", stop);
        ResourceActionRead read = await resourceActions.GetAsync("document", "read", stop);
        IAsyncEnumerable<ResourceActionRead> all = resourceActions.ListAllAsync(
            "document",
            new ResourceActionListOptions(),
            stop
        );
        Page<ResourceActionRead> page = await resourceActions.ListAsync(
            "document",
            new ResourceActionListOptions(),
            stop
        );
        ResourceActionRead updated = await resourceActions.UpdateAsync(
            "document",
            "read",
            new ResourceActionUpdate { Name = "Read" },
            stop
        );
    }
}
