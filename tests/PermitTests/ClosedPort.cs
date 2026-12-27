using System.Net;
using System.Net.Sockets;

namespace PermitSDK.Tests;

/// <summary>
/// A local port that refuses connections. It stays reserved, so no server of another test gets it.
/// </summary>
internal sealed class ClosedPort : IDisposable
{
    private readonly Socket socket =
        new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

    public ClosedPort() => socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));

    public string Url => $"http://{socket.LocalEndPoint}";

    public void Dispose() => socket.Dispose();
}
