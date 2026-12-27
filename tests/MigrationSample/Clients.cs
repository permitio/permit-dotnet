using PermitSDK;
using Sdk = PermitSDK.Permit; // DOTNET-2-15

namespace Documents;

/// <summary>Creates clients in ways that do not begin with the name of the type.</summary>
public static class Clients
{
    public static Sdk ForSupport(string token)
    {
        return new Sdk(token);
    }

    public static Sdk ForReports(string token)
    {
        return new PermitSDK.Permit(token, defaultTenant: "reports"); // DOTNET-2-15, DOTNET-2-08
    }

    public static void Add(IServiceCollection services, string token)
    {
        services.AddKeyedSingleton<Permit>("audit", (_, _) => new(token)); // DOTNET-2-15
    }
}
