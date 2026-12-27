using PermitSDK.OpenAPI;
using PermitSDK.OpenAPI.Models;

namespace Documents;

/// <summary>Follows the copy of the production environment.</summary>
public sealed class Environments(PermitClient api)
{
    public Task<TaskResult_EnvironmentRead_> CopyResult(string task)
    {
        return api.Get_copy_environment_async_resultAsync( // DOTNET-2-70
            task,
            "main",
            "production"
        );
    }
}
