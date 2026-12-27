using System.Net;
using Microsoft.AspNetCore.Http;
using PermitSDK.Models;
using Xunit;
using PdpError = PermitSDK.PDP.OpenAPI.PermitApiException;

namespace PermitSDK.Tests;

// The default proxy belongs to the process, so these tests run alone.
[CollectionDefinition(nameof(PdpConnectionTests), DisableParallelization = true)]
public class PdpConnectionCollection;

[Collection(nameof(PdpConnectionTests))]
public class PdpConnectionTests
{
    private const string Allowed = """{"allow":true}""";

    private static List<CheckQuery> OneQuery => [new("alice", "read", "folder", null)];

    [Theory]
    [InlineData(301)]
    [InlineData(302)]
    [InlineData(303)]
    [InlineData(307)]
    [InlineData(308)]
    public async Task ARedirectIsNotADecision(int status)
    {
        await using var other = await LocalServer.Start(200, Allowed);
        await using var pdp = await LocalServer.Start(context =>
        {
            context.Response.StatusCode = status;
            context.Response.Headers.Location = other.Url + context.Request.Path;
            return Task.CompletedTask;
        });

        var lenient = new Permit("test-only", pdp: pdp.Url);
        Assert.False(await lenient.Check("alice", "read", "folder"));
        Assert.Equal([false], await lenient.BulkCheck(OneQuery));
        Assert.Empty(await lenient.Enforcer.GetUserPermissions("alice"));

        var strict = new Permit("test-only", pdp: pdp.Url, raiseErrors: true);
        var error = await Assert.ThrowsAsync<PdpError>(
            () => strict.Check("alice", "read", "folder")
        );
        Assert.Equal(status, error.StatusCode);
        await Assert.ThrowsAsync<PdpError>(() => strict.BulkCheck(OneQuery));
        await Assert.ThrowsAsync<PdpError>(() => strict.Enforcer.GetUserPermissions("alice"));
        Assert.Empty(other.TakeRequests());
    }

    [Fact]
    public async Task ChecksSendNoCookies()
    {
        await using var pdp = await LocalServer.Start(context =>
        {
            context.Response.Headers.SetCookie = "session=alice; Path=/";
            return context.Response.WriteAsync(Allowed, context.RequestAborted);
        });
        var permit = new Permit("test-only", pdp: pdp.Url, raiseErrors: true);

        await permit.Check("alice", "read", "folder");
        await permit.Check("bob", "read", "folder");

        Assert.Equal([null, null], pdp.TakeRequests().Select(request => request.Cookie));
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("localhost")]
    [InlineData("LOCALHOST")]
    public async Task ChecksToALoopbackPdpUseNoProxy(string host)
    {
        await using var proxy = await LocalServer.Start(200, Allowed);
        await using var pdp = await LocalServer.Start(200, """{"allow":false}""");
        using var _ = new DefaultProxy(proxy.Url);
        var url = pdp.Url.Replace("127.0.0.1", host);
        var permit = new Permit("test-only", pdp: url, raiseErrors: true);

        Assert.False(await permit.Check("alice", "read", "folder"));
        Assert.Single(pdp.TakeRequests());
        Assert.Empty(proxy.TakeRequests());
    }

    [Fact]
    public async Task ChecksToAnotherHostUseTheProxy()
    {
        await using var proxy = await LocalServer.Start(200, Allowed);
        using var _ = new DefaultProxy(proxy.Url);
        var permit = new Permit(
            "test-only", pdp: "http://pdp.example.test:7766", raiseErrors: true
        );

        Assert.True(await permit.Check("alice", "read", "folder"));
        var request = Assert.Single(proxy.TakeRequests());
        Assert.Equal("http://pdp.example.test:7766/allowed", request.Target);
    }

    [Theory]
    [InlineData("synthetic\n")]
    [InlineData("synthetic\r\nX-Other: 1")]
    [InlineData("\"synthetic")]
    [InlineData("synthetic\"key")]
    [InlineData("synthetic,key")]
    public void AnApiKeyThatAHeaderCannotHoldIsNotRepeatedInTheError(string key)
    {
        var config = new Config(key);
        Action[] constructors =
        [
            () => new Permit(key),
            () => new Enforcer(config),
            () => new Api(config),
            () => new ElementsApi(new NewApiConfig { ApiURL = "http://localhost", Token = key })
        ];
        foreach (var constructor in constructors)
        {
            var error = Assert.Throws<ArgumentException>(constructor);
            Assert.DoesNotContain("synthetic", error.ToString());
            Assert.Contains("API key", error.Message);
        }
    }

    private sealed class DefaultProxy : IDisposable
    {
        private readonly IWebProxy previous = HttpClient.DefaultProxy;

        public DefaultProxy(string url) => HttpClient.DefaultProxy = new WebProxy(url);

        public void Dispose() => HttpClient.DefaultProxy = previous;
    }
}
