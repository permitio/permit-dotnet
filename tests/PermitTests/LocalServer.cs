using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Xunit;

namespace PermitSDK.Tests;

/// <summary>An HTTP server on a free local port that keeps the requests it received.</summary>
internal sealed class LocalServer : IAsyncDisposable
{
    private readonly WebApplication app;
    private readonly ConcurrentQueue<ReceivedRequest> requests = new();

    private LocalServer(RequestDelegate reply)
    {
        // The other builders watch settings files, which can block each test for seconds on macOS.
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseKestrelCore();
        app = builder.Build();
        app.Urls.Add("http://127.0.0.1:0");
        app.Run(async context =>
        {
            using var reader = new StreamReader(context.Request.Body);
            requests.Enqueue(new ReceivedRequest(
                context.Features.Get<IHttpRequestFeature>().RawTarget,
                context.Request.Headers.Authorization,
                context.Request.Headers.Cookie,
                await reader.ReadToEndAsync(context.RequestAborted)
            ));
            await reply(context);
        });
    }

    public string Url => app.Urls.Single();

    public static async Task<LocalServer> Start(RequestDelegate reply)
    {
        var server = new LocalServer(reply);
        await server.app.StartAsync(TestContext.Current.CancellationToken);
        return server;
    }

    public static Task<LocalServer> Start(int status, string body = "{}") => Start(context =>
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsync(body, context.RequestAborted);
    });

    /// <summary>Returns the requests received since the last call.</summary>
    public List<ReceivedRequest> TakeRequests()
    {
        var taken = new List<ReceivedRequest>();
        while (requests.TryDequeue(out var request))
        {
            taken.Add(request);
        }
        return taken;
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();
}

internal sealed record ReceivedRequest(
    string Target, string Authorization, string Cookie, string Body
);
