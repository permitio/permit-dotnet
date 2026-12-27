using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;

namespace PermitTests;

/// <summary>
/// A local server that chooses a route by the path of a request. It keeps what it read and answers
/// every request with the status 200 and an empty body.
/// </summary>
internal sealed class RoutingServer : IAsyncDisposable
{
    private readonly WebApplication app;
    private readonly ConcurrentQueue<Received> requests = [];

    private RoutingServer(WebApplication app) => this.app = app;

    /// <summary>A request as the server read it.</summary>
    /// <param name="Target">The path and the query as they came over the network.</param>
    /// <param name="Template">The template of the chosen route, or null without a route.</param>
    /// <param name="Keys">The text that the server found for each placeholder.</param>
    /// <param name="Authorization">The Authorization header.</param>
    public sealed record Received(
        string Target,
        string? Template,
        IReadOnlyList<string> Keys,
        string? Authorization
    );

    public Uri Url => new(app.Urls.Single());

    public int Count => requests.Count;

    /// <summary>Returns the last request.</summary>
    public Received Last => requests.Last();

    /// <summary>Starts a server.</summary>
    /// <param name="templates">The routes, such as <c>/users/{user_id}</c>.</param>
    public static async Task<RoutingServer> StartAsync(IReadOnlyList<string> templates)
    {
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseKestrelCore();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        var server = new RoutingServer(builder.Build());
        server.app.Run(context =>
        {
            var target = context.Features.GetRequiredFeature<IHttpRequestFeature>().RawTarget;
            var path = Uri.UnescapeDataString(target.Split('?')[0]);
            var template = templates.FirstOrDefault(template => KeysOf(template, path) is not null);
            var keys = template is null ? [] : KeysOf(template, path)!;
            var authorization = context.Request.Headers.Authorization.ToString();
            server.requests.Enqueue(new Received(target, template, keys, authorization));
            return Task.CompletedTask;
        });
        await server.app.StartAsync(TestContext.Current.CancellationToken);
        return server;
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();

    /// <summary>Returns the text of each placeholder, or null for a path of another form.</summary>
    private static List<string>? KeysOf(string template, string path)
    {
        var names = template.Split('/');
        var segments = path.Split('/');
        if (names.Length != segments.Length)
        {
            return null;
        }
        var keys = new List<string>();
        foreach (var (name, segment) in names.Zip(segments))
        {
            if (name.StartsWith('{') && segment.Length > 0)
            {
                keys.Add(segment);
            }
            else if (name != segment)
            {
                return null;
            }
        }
        return keys;
    }
}
