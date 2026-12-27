using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace PermitTests;

/// <summary>
/// A local HTTP/1.1 server without a web framework. It keeps every request as it came over the
/// network, and a script decides what goes back, or that nothing does.
/// </summary>
internal sealed class RawServer : IDisposable
{
    private static readonly Lazy<X509Certificate2> Certificate = new(CreateCertificate);

    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource stopped = new();
    private readonly ConcurrentQueue<Request> requests = [];
    private readonly Answer[] answers;
    private int connections;
    private int closedByClient;

    /// <summary>Starts a server.</summary>
    /// <param name="answers">One for each request. The last one stays for all others.</param>
    public RawServer(params Answer[] answers)
    {
        this.answers = answers;
        listener.Start();
        _ = AcceptAsync();
    }

    /// <summary>Sends the reply to a request, and can close the connection.</summary>
    public delegate Task Answer(Request request, Stream connection, CancellationToken stopped);

    /// <summary>A request as it came over the network.</summary>
    public sealed record Request(string Line, IReadOnlyList<string> Headers, string Body)
    {
        public string? Header(string name) =>
            Headers
                .FirstOrDefault(header =>
                    header.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase)
                )
                ?.Split(": ", 2)[1];
    }

    public Uri Url => new($"http://127.0.0.1:{Port}");

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    public IReadOnlyList<Request> Requests => [.. requests];

    public int Connections => connections;

    /// <summary>Counts the connections that the client closed before the reply ended.</summary>
    public int ClosedByClient => closedByClient;

    /// <summary>Answers with a status, and keeps the connection open.</summary>
    public static Answer Status(int status, string body = "", params string[] headers) =>
        (_, connection, stopped) =>
            WriteAsync(connection, Head(status, body.Length, headers) + body, stopped);

    /// <summary>Closes the connection without a reply.</summary>
    public static Answer Close { get; } = (_, connection, _) => connection.DisposeAsync().AsTask();

    /// <summary>Closes the connection in the middle of the body.</summary>
    public static Answer CutBody(int status, params string[] headers) =>
        async (_, connection, stopped) =>
        {
            await WriteAsync(connection, Head(status, 100, headers) + "{", stopped);
            await connection.DisposeAsync();
        };

    /// <summary>
    /// Lets a request of a client through as a proxy, and then is the https server that it goes to.
    /// No client trusts its certificate by itself.
    /// </summary>
    public static Answer Tunnel(Answer answer) =>
        async (_, connection, stopped) =>
        {
            await WriteAsync(connection, "HTTP/1.1 200 OK\r\n\r\n", stopped);
            await using var tls = new SslStream(connection);
            var options = new SslServerAuthenticationOptions
            {
                ServerCertificate = Certificate.Value,
            };
            await tls.AuthenticateAsServerAsync(options, stopped);
            if (await ReadAsync(tls, stopped) is { } request)
            {
                await answer(request, tls, stopped);
            }
        };

    /// <summary>Never answers.</summary>
    public Answer Stall => (_, connection, stopped) => WaitForCloseAsync(connection, stopped);

    /// <summary>Stops in the middle of the body, and leaves the connection open.</summary>
    public Answer StallInBody(int status) =>
        async (_, connection, stopped) =>
        {
            await WriteAsync(connection, Head(status, 100, []) + "{", stopped);
            await WaitForCloseAsync(connection, stopped);
        };

    /// <summary>Sends one byte of an endless body after the other.</summary>
    public Answer Trickle =>
        async (_, connection, stopped) =>
        {
            await WriteAsync(connection, Head(200, 1_000_000, []), stopped);
            await SendUntilClosedAsync(connection, " ", TimeSpan.FromMilliseconds(20), stopped);
        };

    /// <summary>Sends a body without an end or a length, as fast as the client reads it.</summary>
    public Answer Flood =>
        async (_, connection, stopped) =>
        {
            const string Head = "HTTP/1.1 200 OK\r\nTransfer-Encoding: chunked\r\n\r\n";
            await WriteAsync(connection, Head, stopped);
            var chunk = $"100000\r\n{new string(' ', 0x100000)}\r\n";
            await SendUntilClosedAsync(connection, chunk, TimeSpan.Zero, stopped);
        };

    /// <summary>Returns the head of a reply.</summary>
    public static string Head(int status, int length, string[] headers) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"HTTP/1.1 {status} Text\r\nContent-Length: {length}\r\n"
        )
        + string.Concat(headers.Select(header => header + "\r\n"))
        + "\r\n";

    public static async Task WriteAsync(
        Stream connection,
        string text,
        CancellationToken stopped
    ) => await connection.WriteAsync(Encoding.ASCII.GetBytes(text), stopped);

    public void Dispose()
    {
        stopped.Cancel();
        listener.Dispose();
        stopped.Dispose();
    }

    private static X509Certificate2 CreateCertificate()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=test", key, HashAlgorithmName.SHA256);
        var now = DateTimeOffset.UtcNow;
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        // On Windows, a server cannot use a key that exists only in memory.
        var file = certificate.Export(X509ContentType.Pkcs12);
        return X509CertificateLoader.LoadPkcs12(file, null);
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                var client = await listener.AcceptTcpClientAsync(stopped.Token);
                Interlocked.Increment(ref connections);
                _ = ServeAsync(client);
            }
        }
        catch (Exception e) when (e is OperationCanceledException or SocketException)
        {
            // The test is over.
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                var connection = client.GetStream();
                while (await ReadAsync(connection, stopped.Token) is { } request)
                {
                    requests.Enqueue(request);
                    var number = Math.Min(requests.Count, answers.Length);
                    await answers[number - 1](request, connection, stopped.Token);
                }
            }
            catch (Exception e)
                when (e
                        is OperationCanceledException
                            or IOException
                            or ObjectDisposedException
                            or AuthenticationException
                )
            {
                // One side closed the connection, or the test is over.
            }
            // A client that closes a connection keeps its local port for up to a minute, unless
            // the server resets the connection. Many runs in a row would use up all ports.
            client.Client.Close(0);
        }
    }

    private static async Task<Request?> ReadAsync(Stream connection, CancellationToken stopped)
    {
        var head = new StringBuilder();
        var next = new byte[1];
        while (!head.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            if (await connection.ReadAsync(next, stopped) == 0)
            {
                return null;
            }
            head.Append((char)next[0]);
        }
        var lines = head.ToString().Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        var request = new Request(lines[0], lines[1..], "");
        var length = int.Parse(
            request.Header("Content-Length") ?? "0",
            CultureInfo.InvariantCulture
        );
        var body = new byte[length];
        await connection.ReadExactlyAsync(body, stopped);
        return request with { Body = Encoding.UTF8.GetString(body) };
    }

    private async Task WaitForCloseAsync(Stream connection, CancellationToken stopped)
    {
        try
        {
            await connection.ReadAtLeastAsync(new byte[1], 1, false, stopped);
        }
        finally
        {
            Interlocked.Increment(ref closedByClient);
        }
        await connection.DisposeAsync();
    }

    private async Task SendUntilClosedAsync(
        Stream connection,
        string part,
        TimeSpan pause,
        CancellationToken stopped
    )
    {
        try
        {
            while (true)
            {
                await WriteAsync(connection, part, stopped);
                await Task.Delay(pause, stopped);
            }
        }
        finally
        {
            Interlocked.Increment(ref closedByClient);
        }
    }
}
