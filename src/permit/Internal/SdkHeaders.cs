using System.Net.Http.Headers;
using System.Reflection;

namespace PermitSDK.Internal;

/// <summary>The headers that tell Permit which SDK sent a request.</summary>
internal static class SdkHeaders
{
    private static readonly string Version = typeof(Permit)
        .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
        ?.InformationalVersion.Split('+')[0]
        ?? "unknown";

    private static readonly string UserAgent =
        $"permit-dotnet/{Version} (.NET {Environment.Version})";

    public static void AddTo(HttpRequestHeaders headers)
    {
        headers.Add("User-Agent", UserAgent);
        headers.Add("X-Permit-Sdk-Language", "dotnet");
        headers.Add("X-Permit-Sdk-Version", $"dotnet:{Version}");
    }
}
