using Newtonsoft.Json;
using PermitSDK.OpenAPI;

namespace Documents;

/// <summary>Gives a backend job the headers that the proxy adds.</summary>
public sealed class ProxyConfigs(PermitClient api)
{
    public async Task WriteHeaders(string path)
    {
        var config = await api.Get_proxy_configAsync("stripe", "main", "production"); // DOTNET-2-67
        var json = JsonConvert.SerializeObject(config.Secret); // DOTNET-2-67
        await File.WriteAllTextAsync(path, json);
    }
}
