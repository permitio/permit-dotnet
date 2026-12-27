using System.Net;
using System.Reflection;
using Newtonsoft.Json;
using PermitSDK.OpenAPI.Models;
using Xunit;
using ApiClient = PermitSDK.OpenAPI.PermitClient;
using ElementsClient = PermitSDK.NewAPI.PermitClient;
using PdpClient = PermitSDK.PDP.OpenAPI.PermitClient;

namespace PermitSDK.Tests;

public class RequestPathTests
{
    private static readonly string[] RefusedKeys = ["", ".", "..", "a/b"];

    private static readonly string[] RefusedByPdpClient =
    [
        .. RefusedKeys,
        "a?b", "a#b", "a%2Fb", "%2E%2E", "%2e", "a;", "a\\b", "a\nb", "\0", "a\u0085"
    ];

    [Theory]
    [InlineData(typeof(ApiClient), 460, 1212)]
    [InlineData(typeof(ElementsClient), 80, 195)]
    [InlineData(typeof(PdpClient), 14, 14)]
    public async Task GeneratedCallsRefuseUnsendableKeys(Type type, int minCalls, int minKeys)
    {
        var recorder = new Recorder();
        using var http = new HttpClient(recorder);
        var client = Activator.CreateInstance(type, "http://localhost/gateway", http);
        var refusedKeys = type == typeof(PdpClient) ? RefusedByPdpClient : RefusedKeys;
        int calls = 0, keys = 0;

        foreach (var method in PublicCalls(type))
        {
            var pathKeys = await FindPathKeys(client, method, recorder.TakePath);
            calls += pathKeys.Count > 0 ? 1 : 0;
            keys += pathKeys.Count;
            foreach (var key in pathKeys)
            {
                foreach (var refused in refusedKeys)
                {
                    var error = await Record.ExceptionAsync(
                        () => Call(client, method, Arguments(method, key, refused))
                    );
                    Assert.True(
                        error is ArgumentException && recorder.TakePath() == null,
                        $"{method.Name} accepted \"{refused}\" as {key.Name}: {error}"
                    );
                }
            }
        }

        Assert.True(calls >= minCalls, $"Found only {calls} calls with a key in the path.");
        Assert.True(keys >= minKeys, $"Found only {keys} keys in paths.");
    }

    [Theory]
    [InlineData(typeof(ApiClient))]
    [InlineData(typeof(ElementsClient))]
    [InlineData(typeof(PdpClient))]
    public async Task GeneratedCallsSendEveryOtherKey(Type type)
    {
        var recorder = new Recorder();
        using var http = new HttpClient(recorder);
        var client = Activator.CreateInstance(type, "http://localhost/a/../gateway//", http);
        foreach (var method in PublicCalls(type))
        {
            var error = await Record.ExceptionAsync(
                () => Call(client, method, Arguments(method))
            );
            Assert.True(recorder.TakePath() != null, $"{method.Name} sent nothing: {error}");
        }
    }

    [Theory]
    [InlineData("alice")]
    [InlineData("...")]
    [InlineData(".hidden")]
    [InlineData("a..b")]
    [InlineData("%2e%2e")]
    [InlineData("a%2Fb")]
    [InlineData(" ")]
    [InlineData("a?b#c")]
    [InlineData("..\\")]
    [InlineData("a;")]
    [InlineData("document:notes")]
    [InlineData("alice@example.org")]
    [InlineData("\u05d0\u05d1")]
    public async Task OtherKeysAreEscapedIntoOneSegment(string key)
    {
        var recorder = new Recorder();
        using var http = new HttpClient(recorder);
        var client = new ApiClient("http://localhost/gateway", http);
        await Record.ExceptionAsync(() => GetUser(client, key));
        Assert.Equal(
            "/gateway/v2/facts/project/env/users/" + Uri.EscapeDataString(key),
            recorder.TakePath()
        );
    }

    [Theory]
    [InlineData("100%")]
    [InlineData("100%zz")]
    [InlineData("%2")]
    [InlineData("a;b")]
    [InlineData("a b")]
    [InlineData("auth0|123")]
    [InlineData("user+tag@example.com")]
    [InlineData("Jos\u00e9")]
    public async Task ThePdpClientSendsOtherKeysUnchanged(string key)
    {
        await using var server = await LocalServer.Start(404);
        using var http = new HttpClient();
        var client = new PdpClient(server.Url, http);
        await Record.ExceptionAsync(() => SyncUser(client, key));

        Assert.Equal(
            "/facts/users/" + Uri.EscapeDataString(key),
            Assert.Single(server.TakeRequests()).Target
        );
    }

    [Theory]
    [InlineData("", "is empty")]
    [InlineData("..", "has a dot segment, which means another path")]
    [InlineData("a/b", "holds a slash, which servers read as the end of the key")]
    [InlineData("a\\b", "holds one of \\ ? #, which this client does not send")]
    [InlineData("a\tb", "holds a control character, which this client does not send")]
    [InlineData("a%2Fb", "holds a percent escape such as %2F, which this client does not send")]
    [InlineData("a;", "ends with a semicolon, which this client does not send")]
    public async Task TheErrorSaysWhatIsWrongWithTheKey(string key, string problem)
    {
        using var http = new HttpClient(new Recorder());
        var client = new PdpClient("http://localhost", http);
        var error = await Assert.ThrowsAsync<ArgumentException>(() => SyncUser(client, key));
        Assert.Equal($"A key in the path of the request {problem}.", error.Message);
    }

    [Theory]
    [InlineData("Jos\u00e9 ")]
    [InlineData("Jos\u00e9  ")]
    [InlineData("Jose ")]
    [InlineData("\u05d0 ")]
    [InlineData(" ")]
    public async Task SpacesAtTheEndOfAnAddressArrive(string key)
    {
        await using var server = await LocalServer.Start(404);
        using var http = new HttpClient();
        using var httpWithAddress = new HttpClient { BaseAddress = new Uri(server.Url) };
        ApiClient[] clients = [new(server.Url, http), new(null, httpWithAddress)];
        foreach (var client in clients)
        {
            await Record.ExceptionAsync(() => GetUser(client, key));
            Assert.Equal(
                "/v2/facts/project/env/users/" + Uri.EscapeDataString(key),
                Assert.Single(server.TakeRequests()).Target
            );
            await Record.ExceptionAsync(() => client.List_role_assignmentsAsync(
                "project", "env", resource: key,
                cancellationToken: TestContext.Current.CancellationToken
            ));
            Assert.EndsWith(
                "?resource=" + Uri.EscapeDataString(key),
                Assert.Single(server.TakeRequests()).Target
            );
        }

        var elements = new ElementsClient(server.Url, http);
        await Record.ExceptionAsync(() => elements.Get_userAsync(
            user_id: key, proj_id: "project", env_id: "env",
            cancellationToken: TestContext.Current.CancellationToken
        ));
        await Record.ExceptionAsync(() => SyncUser(new PdpClient(server.Url, http), key));
        await Record.ExceptionAsync(() => new Permit(
            "test-only", apiUrl: server.Url, projectId: "project", envId: "env"
        ).Api.GetUser(key));
        var requests = server.TakeRequests();
        Assert.Equal(3, requests.Count);
        Assert.All(requests, request => Assert.EndsWith(
            "/users/" + Uri.EscapeDataString(key), request.Target
        ));
    }

    [Fact]
    public async Task ACallWithoutAnyAddressSaysSo()
    {
        using var http = new HttpClient();
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => GetUser(new ApiClient(null, http), "Jos\u00e9 ")
        );
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task PathsAreCheckedWithoutABaseUrl(string baseUrl)
    {
        var recorder = new Recorder();
        using var http = new HttpClient(recorder) { BaseAddress = new Uri("http://localhost/") };
        var client = new ApiClient(baseUrl, http);
        await Assert.ThrowsAsync<ArgumentException>(() => GetUser(client, ".."));
        Assert.Null(recorder.TakePath());
        await Record.ExceptionAsync(() => GetUser(client, "alice"));
        Assert.Equal("/v2/facts/project/env/users/alice", recorder.TakePath());
    }

    [Fact]
    public async Task ManagementCallsRefuseUnsendableKeysBeforeTheScopeLookup()
    {
        await using var server = await LocalServer.Start(404);
        var scoped = new Permit(
            "test-only", apiUrl: server.Url, projectId: "project", envId: "env"
        ).Api;
        var unscoped = new Permit("test-only", apiUrl: server.Url).Api;
        string TakeTarget() => server.TakeRequests().SingleOrDefault()?.Target;
        int keys = 0;

        foreach (var method in PublicCalls(typeof(Api)))
        {
            foreach (var key in await FindPathKeys(scoped, method, TakeTarget))
            {
                keys++;
                foreach (var refused in RefusedKeys)
                {
                    var error = await Record.ExceptionAsync(
                        () => Call(unscoped, method, Arguments(method, key, refused))
                    );
                    Assert.True(
                        error is ArgumentException && TakeTarget() == null,
                        $"{method.Name} accepted \"{refused}\" as {key.Name}: {error}"
                    );
                }
            }
        }
        Assert.True(keys >= 28, $"Found only {keys} keys in paths.");

        foreach (var refused in RefusedKeys)
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => unscoped.SyncUser(new UserCreate { Key = refused })
            );
            Assert.Null(TakeTarget());
        }
    }

    private static Task<UserRead> GetUser(ApiClient client, string key) => client.Get_userAsync(
        user_id: key, proj_id: "project", env_id: "env",
        cancellationToken: TestContext.Current.CancellationToken
    );

    private static Task SyncUser(PdpClient client, string key) =>
        client.Sync_user_facts_users__user_id__putAsync(
            key, "Bearer test-only", TestContext.Current.CancellationToken
        );

    private static IEnumerable<MethodInfo> PublicCalls(Type type) => type
        .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        .Where(method => !method.IsSpecialName);

    private static async Task<List<ParameterInfo>> FindPathKeys(
        object client, MethodInfo method, Func<string> takePath
    )
    {
        await Record.ExceptionAsync(() => Call(client, method, Arguments(method)));
        var path = takePath()?.Split('?')[0].Split('/') ?? [];
        return method.GetParameters()
            .Where(parameter => parameter.ParameterType == typeof(string)
                && path.Contains(Marker(parameter)))
            .ToList();
    }

    private static string Marker(ParameterInfo parameter) => $"key-{parameter.Position}-";

    private static object[] Arguments(
        MethodInfo method, ParameterInfo replaced = null, string value = null
    ) => method.GetParameters().Select(parameter =>
        parameter == replaced ? value : ArgumentFor(parameter)).ToArray();

    private static object ArgumentFor(ParameterInfo parameter) =>
        Create(parameter.ParameterType, Marker(parameter));

    private static object Create(Type type, string text)
    {
        if (type == typeof(string))
        {
            return text;
        }
        if (type == typeof(Uri))
        {
            return new Uri("http://localhost/" + text);
        }
        return type.IsGenericType && type.IsAssignableFrom(ListOf(type))
            ? Activator.CreateInstance(ListOf(type))
            : FillRequiredProperties(Activator.CreateInstance(type), text);
    }

    private static object FillRequiredProperties(object model, string text)
    {
        foreach (var property in model?.GetType().GetProperties() ?? [])
        {
            if (property.GetCustomAttribute<JsonPropertyAttribute>()?.Required != Required.Always)
            {
                continue;
            }
            var value = property.GetValue(model);
            if (value == null)
            {
                property.SetValue(model, Create(property.PropertyType, text));
            }
            else if (value.GetType().Assembly == typeof(Permit).Assembly)
            {
                FillRequiredProperties(value, text);
            }
        }
        return model;
    }

    private static Type ListOf(Type type) =>
        typeof(List<>).MakeGenericType(type.GetGenericArguments()[0]);

    private static async Task Call(object client, MethodInfo method, object[] arguments)
    {
        var result = method.Invoke(
            client, BindingFlags.DoNotWrapExceptions, null, arguments, null
        );
        if (result is Task task)
        {
            await task;
        }
    }

    private sealed class Recorder : HttpMessageHandler
    {
        private string path;

        public string TakePath() => Interlocked.Exchange(ref path, null);

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken
        )
        {
            path = request.RequestUri.AbsolutePath;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent("{}")
            });
        }
    }
}
