using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace PermitSDK;

/// <summary>
/// Settings of a <see cref="Permit"/> client. The client copies them when it is created, so a later
/// change has no effect on it.
/// </summary>
public sealed class PermitClientOptions
{
    /// <summary>
    /// The API key of a Permit environment, project or organization. If it is null, the client
    /// reads the environment variable <c>PERMIT_API_KEY</c>. Serializers leave it out.
    /// </summary>
    [IgnoreDataMember]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWriting)]
    public string? ApiKey { get; set; }

    /// <summary>
    /// The address of the Permit API. If it is null, the client reads the environment variable
    /// <c>PERMIT_API_URL</c>, and without that it uses <c>https://api.permit.io</c>.
    /// </summary>
    public Uri? ApiUrl { get; set; }

    /// <summary>
    /// The address of the policy decision point (PDP), which answers checks. If it is null, the
    /// client reads the environment variable <c>PERMIT_PDP_URL</c>, and without that it uses
    /// <c>http://localhost:7766</c>.
    /// </summary>
    public Uri? PdpUrl { get; set; }

    /// <summary>
    /// The longest time for a whole call: every attempt, the waits between them and the reply. From
    /// a millisecond to a day, by default 30 seconds.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The time limit of calls to the Permit API, in place of <see cref="Timeout"/>.
    /// </summary>
    public TimeSpan? ApiTimeout { get; set; }

    /// <summary>
    /// The time limit of calls to the PDP, in place of <see cref="Timeout"/>.
    /// </summary>
    public TimeSpan? PdpTimeout { get; set; }

    /// <summary>
    /// How often the client sends a request again, by default 3 times. After status 429 it does so
    /// for every call, and after another failure only if the request cannot do its work twice. Zero
    /// turns this off.
    /// </summary>
    /// <remarks>
    /// .NET itself also sends a GET request again if the server closes the connection without a
    /// reply, up to three times for each attempt of the client. This option does not change that.
    /// </remarks>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// The key or ID of the project that calls to the Permit API act on. Set it together with
    /// <see cref="Environment"/>. If both are null, the client uses the project and the environment
    /// of the API key. The PDP always decides with the data of the environment that its own API key
    /// belongs to.
    /// </summary>
    public string? Project { get; set; }

    /// <summary>
    /// The key or ID of the environment that calls to the Permit API act on. Set it together with
    /// <see cref="Project"/>.
    /// </summary>
    public string? Environment { get; set; }

    /// <summary>
    /// The key of the tenant in which the PDP checks a resource that names none, by default
    /// <c>default</c>. If it is null, such a check throws <see cref="ArgumentException"/> before
    /// anything is sent. Use that in an application with several tenants, so that a check whose
    /// tenant was forgotten cannot be answered for another one.
    /// </summary>
    public string? DefaultTenant { get; set; } = "default";

    /// <summary>
    /// Values for custom policy code in every question to the PDP. A rule that you make in Permit
    /// cannot read them. The context of a call wins for a name that both have. If both have an
    /// object under that name, the two are merged.
    /// </summary>
    public IReadOnlyDictionary<string, object?>? Context { get; set; }

    /// <summary>
    /// Changes the proxy, the TLS settings and the connection pool. The client calls this twice
    /// when it is created: first for the connections to the Permit API, and then for those to the
    /// PDP. It never follows redirects, keeps cookies or uses
    /// <see cref="SocketsHttpHandler.Credentials"/>, whatever this sets.
    /// </summary>
    /// <remarks>
    /// The login for a proxy belongs in the <see cref="System.Net.WebProxy.Credentials"/> of the
    /// proxy. The connections to a PDP on this machine use no proxy. To send them through one, set
    /// <see cref="SocketsHttpHandler.UseProxy"/> to true as well as
    /// <see cref="SocketsHttpHandler.Proxy"/>.
    /// </remarks>
    [IgnoreDataMember]
    [JsonIgnore]
    public Action<SocketsHttpHandler>? ConfigureHandler { get; set; }
}
