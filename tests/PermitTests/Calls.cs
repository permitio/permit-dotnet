using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>Transports and calls for the tests of the transport.</summary>
internal static class Calls
{
    public static readonly ApiKey Key = new("synthetic-key");

    /// <summary>Settings that wait for no time between two attempts.</summary>
    public static readonly TransportSettings NoWaits = new() { Jitter = _ => TimeSpan.Zero };

    /// <summary>A read, which can be sent again after each failure.</summary>
    public static readonly Call Read = Of(Routes.Users.Get);

    /// <summary>A create, which is sent again only after status 429.</summary>
    public static readonly Call Create = Of(Routes.Users.Create);

    /// <summary>A question to the PDP.</summary>
    public static readonly Call Check = Of(Routes.Client.Check);

    /// <summary>Returns a call with a key for each placeholder, and a body for a write.</summary>
    public static Call Of(Route route)
    {
        var keys = Enumerable.Repeat("k", route.Template.Count(c => c == '{')).ToArray();
        var hasBody = route.Method != HttpMethod.Get && route.Method != HttpMethod.Delete;
        return new Call(route, keys) { Body = hasBody ? "{\"a\":1}"u8.ToArray() : null };
    }

    /// <summary>Returns a transport for which one server is both the API and the PDP.</summary>
    public static Transport To(
        RawServer server,
        TransportSettings? settings = null,
        ILogger? logger = null
    ) => To(server.Url, settings, logger);

    public static Transport To(
        Uri url,
        TransportSettings? settings = null,
        ILogger? logger = null
    ) =>
        new(
            Endpoint.Api(url, Key),
            Endpoint.Pdp(url, Key),
            settings ?? NoWaits,
            logger ?? NullLogger.Instance
        );

    /// <summary>Returns the JSON of a model with a value in each field, such as "text".</summary>
    public static string SampleOf(string model) => ModelSample.All[model].Json.ToJsonString();

    /// <summary>Sends a call that the test can cancel only as a whole.</summary>
    public static Task<Reply> SendAsync(this Transport transport, Call call) =>
        transport.SendAsync(call, TestContext.Current.CancellationToken);
}
