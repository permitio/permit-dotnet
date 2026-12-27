using System.Net;
using System.Runtime.CompilerServices;
using PermitSDK;

namespace PermitTests;

public class OfflineTests
{
    // With a mistake in the library, a client can forget the address of a test's server and use
    // the one of Permit's API. .NET can't use this proxy, so such a request fails and isn't sent.
    // The client uses no proxy for a server on the same machine.
    [ModuleInitializer]
    internal static void SendNothingToAnotherMachine() =>
        HttpClient.DefaultProxy = new WebProxy("ftp://127.0.0.1:9");

    [Theory]
    [InlineData("http://api.example.com")]
    [InlineData("https://api.example.com")]
    public async Task A_test_sends_nothing_to_another_machine(string url)
    {
        using var transport = Calls.To(new Uri(url));
        var error = await Assert.ThrowsAsync<PermitConnectionException>(() =>
            transport.SendAsync(Calls.Read)
        );
        Assert.IsType<NotSupportedException>(error.InnerException);
    }
}
