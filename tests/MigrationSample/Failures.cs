using System.Text.Json;
using PermitSDK;
using PermitSDK.OpenAPI.Models;

namespace Documents;

/// <summary>Handles calls that fail.</summary>
public sealed class Failures(Permit permit, ILogger<Failures> logger)
{
    public async Task<RoleRead> FindRole(string key)
    {
        try
        {
            return await permit.Api.GetRole(key);
        }
        catch (PermitApiException error) when (error.StatusCode == 404) // DOTNET-2-05
        {
            return null;
        }
        catch (HttpRequestException) // DOTNET-2-05
        {
            await Task.Delay(TimeSpan.FromSeconds(1)); // DOTNET-2-11
            return await permit.Api.GetRole(key);
        }
        catch (TaskCanceledException) // DOTNET-2-05
        {
            throw new TimeoutException("The API did not answer in time.");
        }
    }

    public async Task<bool> Check(string user)
    {
        try
        {
            return await permit.Check(user, "read", "document"); // DOTNET-2-02
        }
        catch (JsonException) // DOTNET-2-05
        {
            return false;
        }
        catch (OperationCanceledException) // DOTNET-2-05
        {
            return false;
        }
        catch (Exception error) // DOTNET-2-05
        {
            if (error.Message.Contains("Cannot reach the PDP")) // DOTNET-2-05
            {
                logger.LogCritical("The PDP is down.");
            }
            return false;
        }
    }

    public async Task<bool> TryDeleteRole(string key)
    {
        try
        {
            await permit.Api.DeleteRole(key);
            return true;
        }
        catch // DOTNET-2-05
        {
            return false;
        }
    }

    /// <summary>Raises an alert for these lines of the log.</summary>
    public static bool IsAlert(string line)
    {
        return line.Contains("PDP check failed") // DOTNET-2-16
            || line.Contains("PDP check returned"); // DOTNET-2-16
    }
}
