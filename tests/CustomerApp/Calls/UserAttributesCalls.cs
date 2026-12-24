using PermitSDK;
using PermitSDK.Api;

internal static class UserAttributesCalls
{
    public static async Task MakeAsync(UserAttributesService userAttributes, CancellationToken stop)
    {
        ResourceAttributeRead created = await userAttributes.CreateAsync(
            new ResourceAttributeCreate { Key = "office", Type = AttributeType.String },
            stop
        );
        await userAttributes.DeleteAsync("office", stop);
        ResourceAttributeRead read = await userAttributes.GetAsync("office", stop);
        IAsyncEnumerable<ResourceAttributeRead> all = userAttributes.ListAllAsync(
            new ListOptions(),
            stop
        );
        Page<ResourceAttributeRead> page = await userAttributes.ListAsync(new ListOptions(), stop);
        ResourceAttributeRead updated = await userAttributes.UpdateAsync(
            "office",
            new ResourceAttributeUpdate { Type = AttributeType.String },
            stop
        );
    }
}
