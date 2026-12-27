using PermitSDK;
using PermitSDK.Api;

internal static class ResourceInstancesCalls
{
    public static async Task MakeAsync(
        ResourceInstancesService resourceInstances,
        CancellationToken stop
    )
    {
        Dictionary<string, object?> attributes = new() { ["office"] = 3 };
        await resourceInstances.BulkDeleteAsync(["document:report-7"], stop);
        await resourceInstances.BulkReplaceAsync(
            [
                new ResourceInstanceCreate
                {
                    Key = "report-7",
                    Resource = "document",
                    Tenant = "acme",
                },
            ],
            stop
        );
        ResourceInstanceRead created = await resourceInstances.CreateAsync(
            new ResourceInstanceCreate
            {
                Key = "report-7",
                Resource = "document",
                Tenant = "acme",
            },
            stop
        );
        await resourceInstances.DeleteAsync("document:report-7", stop);
        ResourceInstanceRead read = await resourceInstances.GetAsync("document:report-7", stop);
        IAsyncEnumerable<ResourceInstanceRead> all = resourceInstances.ListAllAsync(
            new ResourceInstanceListOptions(),
            stop
        );
        IAsyncEnumerable<ResourceInstanceDetailedRead> allDetailed =
            resourceInstances.ListAllDetailedAsync(new ResourceInstanceListOptions(), stop);
        Page<ResourceInstanceRead> page = await resourceInstances.ListAsync(
            new ResourceInstanceListOptions(),
            stop
        );
        Page<ResourceInstanceDetailedRead> pageOfDetailed =
            await resourceInstances.ListDetailedAsync(new ResourceInstanceListOptions(), stop);
        ResourceInstanceRead updated = await resourceInstances.UpdateAsync(
            "document:report-7",
            new ResourceInstanceUpdate { Attributes = attributes },
            stop
        );
        ResourceInstancesService waiting = resourceInstances.WithWaitForSync(
            TimeSpan.FromSeconds(10),
            SyncPolicy.Fail
        );
    }
}
