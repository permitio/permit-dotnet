using PermitSDK.OpenAPI;

namespace Documents;

/// <summary>Writes the settings of a PDP.</summary>
public sealed class ApiKeys(PermitClient api)
{
    public async Task WriteSettings(string path)
    {
        var key = await api.Get_environment_api_keyAsync("main", "production"); // DOTNET-2-66
        await File.WriteAllTextAsync(path, $"PDP_API_KEY={key.Secret}"); // DOTNET-2-66
    }
}
