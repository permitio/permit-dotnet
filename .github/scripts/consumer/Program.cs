// Uses the installed package with a local stand-in for the PDP, so that the SDK and its
// dependencies load and run on this .NET version.
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text.Json;
using PermitSDK;

string expected = args[0];
string runtime = args[1];
string tested = args[2];
TimeSpan limit = TimeSpan.FromSeconds(30);

string? version = typeof(Permit)
    .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
    ?.InformationalVersion.Split('+')[0];
if (version != expected || Environment.Version.Major.ToString() != runtime)
{
    Console.Error.WriteLine($"Loaded Permit {version} on .NET {Environment.Version}.");
    return 1;
}

// Compared here and not in Bash, because Windows has no unzip.
using (ZipArchive package = ZipFile.OpenRead(tested))
{
    string name = $"lib/net{runtime}.0/Permit.dll";
    ZipArchiveEntry library = package.GetEntry(name)
        ?? throw new InvalidOperationException($"The tested package has no {name}.");
    using Stream content = library.Open();
    using var bytes = new MemoryStream();
    content.CopyTo(bytes);
    if (!File.ReadAllBytes(typeof(Permit).Assembly.Location).SequenceEqual(bytes.ToArray()))
    {
        Console.Error.WriteLine($"The project did not get the tested {name}.");
        return 1;
    }
}

using var probe = new TcpListener(IPAddress.Loopback, 0);
probe.Start();
int port = ((IPEndPoint)probe.LocalEndpoint).Port;
probe.Stop();

using var pdp = new HttpListener();
pdp.Prefixes.Add($"http://localhost:{port}/");
pdp.Start();

using var permit = new Permit(
    new PermitClientOptions
    {
        ApiKey = "placeholder",
        PdpUrl = new Uri($"http://localhost:{port}"),
        Timeout = limit,
    }
);
foreach (bool allow in new[] { true, false })
{
    Task<bool> check = permit.CheckAsync("john@permit.io", "read", "document");
    HttpListenerContext call = await pdp.GetContextAsync().WaitAsync(limit);
    call.Response.ContentType = "application/json";
    call.Response.Close(JsonSerializer.SerializeToUtf8Bytes(new { allow }), willBlock: true);
    if (await check != allow)
    {
        Console.Error.WriteLine($"The check did not return {allow}.");
        return 1;
    }
}

Console.WriteLine($"Permit {version} checked permissions on .NET {Environment.Version}");
return 0;
