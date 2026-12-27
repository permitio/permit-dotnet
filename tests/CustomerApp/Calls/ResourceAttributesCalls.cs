using PermitSDK;
using PermitSDK.Api;

internal static class ResourceAttributesCalls
{
    public static async Task MakeAsync(
        ResourceAttributesService resourceAttributes,
        CancellationToken stop
    )
    {
        ResourceAttributeRead created = await resourceAttributes.CreateAsync(
            "document",
            new ResourceAttributeCreate { Key = "office", Type = AttributeType.String },
            stop
        );
        await resourceAttributes.DeleteAsync("document", "office", stop);
        ResourceAttributeRead read = await resourceAttributes.GetAsync("document", "office", stop);
        IAsyncEnumerable<ResourceAttributeRead> all = resourceAttributes.ListAllAsync(
            "document",
            new ListOptions(),
            stop
        );
        Page<ResourceAttributeRead> page = await resourceAttributes.ListAsync(
            "document",
            new ListOptions(),
            stop
        );
        ResourceAttributeRead updated = await resourceAttributes.UpdateAsync(
            "document",
            "office",
            new ResourceAttributeUpdate { Type = AttributeType.String },
            stop
        );
    }
}
