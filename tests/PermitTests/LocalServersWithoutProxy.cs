using System.Net;
using System.Runtime.CompilerServices;

namespace PermitSDK.Tests;

/// <summary>Reaches the local servers of the tests directly, also on a machine with a proxy.</summary>
internal sealed class LocalServersWithoutProxy(IWebProxy machineProxy) : IWebProxy
{
    public ICredentials Credentials
    {
        get => machineProxy.Credentials;
        set => machineProxy.Credentials = value;
    }

    [ModuleInitializer]
    public static void Use() =>
        HttpClient.DefaultProxy = new LocalServersWithoutProxy(HttpClient.DefaultProxy);

    public Uri GetProxy(Uri destination) => machineProxy.GetProxy(destination);

    public bool IsBypassed(Uri host) => host.IsLoopback || machineProxy.IsBypassed(host);
}
