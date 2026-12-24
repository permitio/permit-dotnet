using PermitSDK;
using PermitSDK.Api;

internal static class ApiKeysCalls
{
    public static async Task MakeAsync(ApiKeysService apiKeys, CancellationToken stop)
    {
        ApiKeyRead created = await apiKeys.CreateAsync(
            new ApiKeyCreate { OrganizationId = "5f2d" },
            stop
        );
        await apiKeys.DeleteAsync("5f2d", stop);
        ApiKeyRead read = await apiKeys.GetAsync("5f2d", stop);
        ApiKeyRead readEnvironmentKey = await apiKeys.GetEnvironmentKeyAsync(
            "main",
            "production",
            stop
        );
        IAsyncEnumerable<ApiKeyRead> all = apiKeys.ListAllAsync(new ApiKeyListOptions(), stop);
        Page<ApiKeyRead> page = await apiKeys.ListAsync(new ApiKeyListOptions(), stop);
        ApiKeyRead rotatedSecret = await apiKeys.RotateSecretAsync("5f2d", stop);
    }
}
