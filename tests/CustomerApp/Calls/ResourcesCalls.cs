using PermitSDK;
using PermitSDK.Api;

internal static class ResourcesCalls
{
    public static async Task MakeAsync(ResourcesService resources, CancellationToken stop)
    {
        Dictionary<string, ActionBlockEditable> actions = new() { ["read"] = new() };
        ResourceRead created = await resources.CreateAsync(
            new ResourceCreate
            {
                Key = "document",
                Name = "Document",
                Actions = actions,
            },
            stop
        );
        await resources.DeleteAsync("document", stop);
        ResourceRead read = await resources.GetAsync("document", stop);
        IAsyncEnumerable<ResourceRead> all = resources.ListAllAsync(
            new ResourceListOptions(),
            stop
        );
        Page<ResourceRead> page = await resources.ListAsync(new ResourceListOptions(), stop);
        ResourceRead replaced = await resources.ReplaceAsync(
            "document",
            new ResourceReplace { Name = "Document", Actions = actions },
            stop
        );
        ResourceRead updated = await resources.UpdateAsync(
            "document",
            new ResourceUpdate { Name = "Document" },
            stop
        );
    }
}
