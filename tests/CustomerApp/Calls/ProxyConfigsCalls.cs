using PermitSDK;
using PermitSDK.Api;

internal static class ProxyConfigsCalls
{
    public static async Task MakeAsync(ProxyConfigsService proxyConfigs, CancellationToken stop)
    {
        ProxyConfigRead created = await proxyConfigs.CreateAsync(
            new ProxyConfigCreate
            {
                Key = "payments",
                Name = "Payments",
                Secret = ProxyConfigSecret.Bearer("synthetic"),
            },
            stop
        );
        await proxyConfigs.DeleteAsync("payments", stop);
        ProxyConfigRead read = await proxyConfigs.GetAsync("payments", stop);
        IAsyncEnumerable<ProxyConfigRead> all = proxyConfigs.ListAllAsync(new ListOptions(), stop);
        Page<ProxyConfigRead> page = await proxyConfigs.ListAsync(new ListOptions(), stop);
        ProxyConfigRead updated = await proxyConfigs.UpdateAsync(
            "payments",
            new ProxyConfigUpdate { Name = "Payments" },
            stop
        );
    }
}
