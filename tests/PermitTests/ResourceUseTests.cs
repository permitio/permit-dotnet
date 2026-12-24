using System.Diagnostics;
using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using PermitSDK.Models;
using Xunit;

namespace PermitSDK.Tests;

public class ResourceUseTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    [Fact]
    public void NewClientsAddNoThreads()
    {
        _ = new Permit("test-only");
        var before = CountThreads();
        for (int i = 0; i < 1000; i++)
        {
            _ = new Permit("test-only");
        }

        // The other tests run at the same time and need a few threads of their own.
        Assert.InRange(CountThreads(), 1, before + 100);
    }

    [Fact]
    public async Task CallsFinishWhileTheCallerBlocksItsOnlyThread()
    {
        int requests = 0;
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseKestrelCore();
        await using var server = builder.Build();
        server.Urls.Add("http://127.0.0.1:0");
        server.Run(context =>
        {
            Interlocked.Increment(ref requests);
            return context.Response.WriteAsync($$"""
                {"project_id":"{{Guid.NewGuid()}}","environment_id":"{{Guid.NewGuid()}}"}
                """);
        });
        await server.StartAsync(TestContext.Current.CancellationToken);
        var url = server.Urls.Single();

        int calls = 0;
        foreach (var type in new[] {
            typeof(Permit), typeof(Enforcer), typeof(Api), typeof(ElementsApi)
        })
        {
            foreach (var method in AsyncMethods(type))
            {
                var permit = new Permit("test-only", pdp: url, apiUrl: url);
                object target = type == typeof(Permit) ? permit
                    : type == typeof(Enforcer) ? permit.Enforcer
                    : type == typeof(Api) ? permit.Api : permit.Elements;
                requests = 0;
                Assert.True(
                    FinishesOnBlockedThread(() => Call(target, method)),
                    $"{type.Name}.{method.Name} waits for the thread that its caller blocks."
                );
                // Management calls look up the scope of the API key first.
                Assert.InRange(requests, type == typeof(Api) ? 2 : 1, 2);
                calls++;
            }
        }
        Assert.InRange(calls, 48, int.MaxValue);
    }

    [Fact]
    public async Task TheTimeLimitCoversTheReplyBody()
    {
        using var http = new HttpClient(new StalledBodyHandler())
        {
            Timeout = TimeSpan.FromMilliseconds(100)
        };
        var calls = typeof(Permit).Assembly.GetExportedTypes()
            .Where(type => type.GetConstructor([typeof(string), typeof(HttpClient)]) != null)
            .SelectMany(type =>
            {
                var client = Activator.CreateInstance(type, "http://localhost", http);
                return AsyncMethods(type).Select(method => Record.ExceptionAsync(
                    () => Call(client, method)
                ).AsTask());
            })
            .ToList();
        Assert.InRange(calls.Count, 428, int.MaxValue);

        var errors = await Task.WhenAll(calls)
            .WaitAsync(Limit, TestContext.Current.CancellationToken);
        Assert.All(errors, error => Assert.IsType<TimeoutException>(error?.InnerException));
    }

    private static int CountThreads()
    {
        using var process = Process.GetCurrentProcess();
        return process.Threads.Count;
    }

    private static bool FinishesOnBlockedThread(Func<Task> call)
    {
        bool finished = false;
        var thread = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new BlockedThreadContext());
            finished = ((IAsyncResult)call()).AsyncWaitHandle.WaitOne(Limit);
        });
        thread.Start();
        thread.Join();
        return finished;
    }

    private static IEnumerable<MethodInfo> AsyncMethods(Type type) => type
        .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        .Where(method => method.ReturnType.IsAssignableTo(typeof(Task)));

    private static Task Call(object target, MethodInfo method) => (Task)method.Invoke(
        target, method.GetParameters().Select(item => ArgumentFor(item.ParameterType)).ToArray()
    );

    private static object ArgumentFor(Type type)
    {
        if (type == typeof(string))
        {
            return "key";
        }
        if (type == typeof(UserKey))
        {
            return new UserKey("alice");
        }
        if (type == typeof(ResourceInput))
        {
            return new ResourceInput("folder");
        }
        if (type.IsArray)
        {
            return Array.CreateInstance(type.GetElementType(), 0);
        }
        if (type.IsInterface)
        {
            var items = type.GetGenericArguments();
            type = (items.Length == 2 ? typeof(Dictionary<,>) : typeof(List<>))
                .MakeGenericType(items);
        }
        var argument = Activator.CreateInstance(type);
        FillTexts(argument);
        return argument;
    }

    // A body without its required texts is refused before a request is sent.
    private static void FillTexts(object body)
    {
        if (body?.GetType().Assembly != typeof(Permit).Assembly)
        {
            return;
        }
        foreach (var property in body.GetType().GetProperties())
        {
            if (property.PropertyType == typeof(string) && property.CanWrite)
            {
                property.SetValue(body, "key");
            }
            else if (property.PropertyType == typeof(Uri) && property.CanWrite)
            {
                property.SetValue(body, new Uri("http://localhost"));
            }
            else
            {
                FillTexts(property.GetValue(body));
            }
        }
    }

    /// <summary>The thread of a desktop window that waits for a result.</summary>
    private sealed class BlockedThreadContext : SynchronizationContext
    {
        // Posted work needs the blocked thread, so it never runs.
        public override void Post(SendOrPostCallback callback, object state) { }
    }

    private sealed class StalledBodyHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken
        ) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StalledContent()
        });
    }

    private sealed class StalledContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext context) =>
            SerializeToStreamAsync(stream, context, CancellationToken.None);

        protected override Task SerializeToStreamAsync(
            Stream stream, TransportContext context, CancellationToken cancellationToken
        ) => Task.Delay(Timeout.Infinite, cancellationToken);

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }
}
