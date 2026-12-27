using System.Text.Json;
using PermitSDK.Models;
using Xunit;
using PdpError = PermitSDK.PDP.OpenAPI.PermitApiException;

namespace PermitSDK.Tests;

public class DecisionReplyTests
{
    private static List<CheckQuery> TwoQueries =>
    [
        new("alice", "read", "folder:one", null),
        new("alice", "read", "folder:two", null)
    ];

    private static List<CheckQueryObj> TwoObjectQueries =>
    [
        new(new UserKey("alice"), "read", new ResourceInput("folder", "one"), null),
        new(new UserKey("alice"), "read", new ResourceInput("folder", "two"), null)
    ];

    [Theory]
    [InlineData("""{"allow":true}""", true)]
    [InlineData("""{"allow":false}""", false)]
    [InlineData("""{"allow":true,"result":false,"debug":{"allow":false},"query":null}""", true)]
    [InlineData("""{"allow":false,"result":true,"Allow":true}""", false)]
    [InlineData(
        """
        {"allow":true,"query":{"action":"read","user":{"key":"alice"},
         "resource":{"type":"folder","key":"one","tenant":"default","attributes":{"a":1}}}}
        """,
        true
    )]
    public async Task CheckReadsOneBooleanDecision(string reply, bool expected)
    {
        await using var server = await LocalServer.Start(200, reply);
        Assert.Equal(expected, await Lenient(server).Check("alice", "read", "folder"));
        Assert.Equal(expected, await Strict(server).Check("alice", "read", "folder"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"Allow":true}""")]
    [InlineData("""{"result":true}""")]
    [InlineData("""{"result":{"allow":true}}""")]
    [InlineData("""{"allow":null}""")]
    [InlineData("""{"allow":1}""")]
    [InlineData("""{"allow":"true"}""")]
    [InlineData("""{"allow":[true]}""")]
    [InlineData("""{"allow":true,"allow":true}""")]
    [InlineData("""{"allow":false,"allow":true}""")]
    [InlineData("""{"allow":false,"\u0061llow":true}""")]
    [InlineData("""{"allow":true,"query":"text"}""")]
    [InlineData("""{"allow":true} {"allow":true}""")]
    public async Task CheckDeniesOrThrowsOnAnyOtherReply(string reply)
    {
        await using var server = await LocalServer.Start(200, reply);
        Assert.False(await Lenient(server).Check("alice", "read", "folder"));
        await Assert.ThrowsAsync<JsonException>(
            () => Strict(server).Check("alice", "read", "folder")
        );
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("null")]
    [InlineData("[true,true]")]
    [InlineData("{}")]
    [InlineData("""{"allow":null}""")]
    [InlineData("""{"allow":true}""")]
    [InlineData("""{"allow":{"allow":true}}""")]
    [InlineData("""{"allow":[]}""")]
    [InlineData("""{"allow":[{"allow":true}]}""")]
    [InlineData("""{"allow":[{"allow":true},{"allow":true},{"allow":true}]}""")]
    [InlineData("""{"allow":[{"allow":true},{}]}""")]
    [InlineData("""{"allow":[{"allow":true},null]}""")]
    [InlineData("""{"allow":[true,true]}""")]
    [InlineData("""{"allow":[{"allow":true},{"allow":"true"}]}""")]
    [InlineData("""{"allow":[{"allow":true},{"allow":false,"allow":true}]}""")]
    [InlineData(
        """{"allow":[{"allow":false},{"allow":false}],"allow":[{"allow":true},{"allow":true}]}"""
    )]
    public async Task BulkCheckDeniesEveryCheckOrThrowsOnAnyOtherReply(string reply)
    {
        await using var server = await LocalServer.Start(200, reply);
        await AssertEveryCheckIsDenied(Lenient(server));

        var strict = Strict(server);
        await Assert.ThrowsAsync<JsonException>(() => strict.BulkCheck(TwoQueries));
        await Assert.ThrowsAsync<JsonException>(() => strict.BulkCheck(TwoObjectQueries));
        await Assert.ThrowsAsync<JsonException>(() => strict.BulkCheckVerbose(TwoObjectQueries));
    }

    [Theory]
    [InlineData(201)]
    [InlineData(307)]
    [InlineData(401)]
    [InlineData(404)]
    [InlineData(503)]
    public async Task AFailedStatusDeniesEveryCheckOrThrows(int status)
    {
        const string reply = """{"allow":[{"allow":true},{"allow":true}]}""";
        await using var server = await LocalServer.Start(status, reply);
        await AssertEveryCheckIsDenied(Lenient(server));

        var strict = Strict(server);
        var error = await Assert.ThrowsAsync<PdpError>(() => strict.BulkCheck(TwoQueries));
        Assert.Equal(status, error.StatusCode);
        await Assert.ThrowsAsync<PdpError>(() => strict.BulkCheckVerbose(TwoObjectQueries));
    }

    [Fact]
    public async Task AnUnreachablePdpDeniesEveryCheckOrThrows()
    {
        using var port = new ClosedPort();
        await AssertEveryCheckIsDenied(new Permit("test-only", pdp: port.Url));

        var strict = new Permit("test-only", pdp: port.Url, raiseErrors: true);
        await Assert.ThrowsAsync<HttpRequestException>(() => strict.BulkCheck(TwoQueries));
        await Assert.ThrowsAsync<HttpRequestException>(
            () => strict.BulkCheckVerbose(TwoObjectQueries)
        );
    }

    [Fact]
    public async Task ABulkCheckWithoutQueriesHasNoDecisions()
    {
        await using var server = await LocalServer.Start(200, """{"allow":[]}""");
        Assert.Empty(await Strict(server).BulkCheck(new List<CheckQuery>()));
        await using var failing = await LocalServer.Start(503);
        Assert.Empty(await Lenient(failing).BulkCheck(new List<CheckQuery>()));
    }

    [Theory]
    [InlineData(503, "{}")]
    [InlineData(200, "null")]
    [InlineData(200, "[]")]
    [InlineData(200, "invalid")]
    public async Task PermissionLookupThrowsOnAFailedReplyWhenErrorsAreRequested(
        int status, string reply
    )
    {
        await using var server = await LocalServer.Start(status, reply);
        Assert.Empty(await Lenient(server).Enforcer.GetUserPermissions("alice"));
        var error = await Assert.ThrowsAsync<PdpError>(
            () => Strict(server).Enforcer.GetUserPermissions("alice")
        );
        Assert.Equal(status, error.StatusCode);
    }

    private static Permit Lenient(LocalServer server) => new("test-only", pdp: server.Url);

    private static Permit Strict(LocalServer server) =>
        new("test-only", pdp: server.Url, raiseErrors: true);

    private static async Task AssertEveryCheckIsDenied(Permit permit)
    {
        Assert.Equal([false, false], await permit.BulkCheck(TwoQueries));
        Assert.Equal([false, false], await permit.BulkCheck(TwoObjectQueries));
        var verbose = await permit.BulkCheckVerbose(TwoObjectQueries);
        Assert.Equal(["one", "two"], verbose.Select(result => result.Query.resource.key));
        Assert.All(verbose, result => Assert.False(result.Result));
    }
}
