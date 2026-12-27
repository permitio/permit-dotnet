using System.Net.Http.Headers;
using System.Text;

namespace PermitSDK.Internal;

/// <summary>
/// The Permit API or a PDP: its address and the API key for it. Only this class builds the address
/// of a request or attaches the API key, so the key goes only to a configured server.
/// </summary>
internal sealed class Endpoint
{
    private readonly string address;
    private readonly ApiKey apiKey;

    private Endpoint(Target target, Uri url, string setting, ApiKey apiKey)
    {
        ArgumentNullException.ThrowIfNull(url, setting);
        if (ProblemOf(url) is { } problem)
        {
            throw new ArgumentException(problem, setting);
        }
        IsPdp = target == Target.Pdp;
        this.apiKey = apiKey;
        Server = url.GetLeftPart(UriPartial.Authority);
        if (url.HostNameType == UriHostNameType.IPv6)
        {
            // Of all the parts of Uri, only this one has the zone, such as fe80::1%eth0.
            Server = Server.Replace(url.Host, $"[{url.IdnHost}]", StringComparison.Ordinal);
        }
        address = Server + url.AbsolutePath.TrimEnd('/');
        var host = url.IdnHost.TrimEnd('.');
        // RFC 6761 keeps these names for the machine itself. Uri knows only "localhost".
        IsLoopback =
            url.IsLoopback
            || host == "localhost"
            || host.EndsWith(".localhost", StringComparison.Ordinal);
        // A name under localhost counts here too.
        IsUnencrypted = url.Scheme == Uri.UriSchemeHttp && !url.IsLoopback;
        IsCloudPdp = IsPdp && host == "cloudpdp.api.permit.io";
        Redactor = new Redactor(apiKey);
    }

    /// <summary>Whether this is a PDP, and not the Permit API.</summary>
    public bool IsPdp { get; }

    /// <summary>Whether the server runs on the machine or in the container of the client.</summary>
    public bool IsLoopback { get; }

    /// <summary>
    /// Whether requests travel without HTTPS, and not to <c>localhost</c> or a loopback address.
    /// </summary>
    public bool IsUnencrypted { get; }

    /// <summary>Whether this is the PDP that Permit runs, which does not take facts.</summary>
    public bool IsCloudPdp { get; }

    /// <summary>The scheme, host and port, to show in a message.</summary>
    public string Server { get; }

    /// <summary>Removes the API key from text about this endpoint.</summary>
    public Redactor Redactor { get; }

    /// <summary>Creates the endpoint of the Permit API.</summary>
    /// <param name="url">The address.</param>
    /// <param name="apiKey">The API key.</param>
    /// <param name="setting">Where the address came from, for the error.</param>
    /// <exception cref="ArgumentException">
    /// The address is not one of a server. The message does not quote it.
    /// </exception>
    public static Endpoint Api(Uri url, ApiKey apiKey, string setting = "options.ApiUrl") =>
        new(Target.Api, url, setting, apiKey);

    /// <summary>Creates the endpoint of a PDP.</summary>
    /// <param name="url">The address.</param>
    /// <param name="apiKey">The API key.</param>
    /// <param name="setting">Where the address came from, for the error.</param>
    /// <exception cref="ArgumentException">
    /// The address is not one of a server. The message does not quote it.
    /// </exception>
    public static Endpoint Pdp(Uri url, ApiKey apiKey, string setting = "options.PdpUrl") =>
        new(Target.Pdp, url, setting, apiKey);

    /// <summary>Creates a request to this endpoint, with its address and the API key.</summary>
    /// <param name="route">The operation.</param>
    /// <param name="query">The query parameters.</param>
    /// <param name="keys">A key for each placeholder of the route, in order.</param>
    /// <exception cref="ArgumentException">A key is not safe to send.</exception>
    public HttpRequestMessage Request(Route route, Query query, params ReadOnlySpan<string?> keys)
    {
        // Every key and value is encoded already. Without this option, Uri changes some of them: on
        // .NET 11 it drops a space at the end if the address has a letter outside ASCII.
        var asWritten = new UriCreationOptions
        {
            DangerousDisablePathAndQueryCanonicalization = true,
        };
#pragma warning disable RS0030 // The one place that builds the address of a request.
        var url = new Uri(address + route.Path(keys) + query.Encoded(), asWritten);
#pragma warning restore RS0030
        var request = new QuietRequest(route, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Reveal());
        return request;
    }

    private static string? ProblemOf(Uri url)
    {
        if (
            !url.IsAbsoluteUri
            || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
        )
        {
            return "The address must start with http:// or https://.";
        }
        if (url.UserInfo.Length > 0)
        {
            return "The address must not hold a user name or password.";
        }
        if (url.AbsoluteUri.AsSpan().ContainsAny('?', '#'))
        {
            return "The address must not hold a query or a fragment.";
        }
        return HasAsciiHost(url) ? null : "The host in the address is not a valid name.";
    }

    /// <summary>
    /// Returns whether the host has a form in ASCII. Nothing can be sent to one without it.
    /// </summary>
    private static bool HasAsciiHost(Uri url)
    {
        try
        {
            return Ascii.IsValid(url.IdnHost);
        }
        catch (UriFormatException)
        {
            return false;
        }
    }

    /// <summary>
    /// A request whose text is only its operation. The text of the base class has every header.
    /// </summary>
    private sealed class QuietRequest(Route route, Uri url) : HttpRequestMessage(route.Method, url)
    {
        public override string ToString() => route.Operation;
    }
}
