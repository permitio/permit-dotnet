using System.Text.Json;
using PermitSDK.Models;
using Xunit;

namespace PermitSDK.Tests;

public class BulkCheckContextTests
{
    private static readonly string[] ExpectedContexts =
    [
        """{"channel":"web","region":"eu"}""",
        """{"channel":"web","region":"us"}""",
        """{"channel":"web","device":"phone","region":"eu"}""",
        """{"channel":"web","region":"eu"}"""
    ];

    private static Dictionary<string, string> Shared =>
        new() { ["channel"] = "web", ["region"] = "eu" };

    private static List<Dictionary<string, string>> OwnContexts =>
        [null, new() { ["region"] = "us" }, new() { ["device"] = "phone" }, []];

    private static List<CheckQuery> Queries => OwnContexts
        .Select(own => new CheckQuery("alice", "read", "folder:notes", own))
        .ToList();

    private static List<CheckQueryObj> ObjectQueries => OwnContexts
        .Select(own => new CheckQueryObj(
            new UserKey("alice"), "read", new ResourceInput("folder", "notes"), own))
        .ToList();

    [Fact]
    public async Task EachCheckSendsItsOwnContextOverTheSharedContext()
    {
        await using var server = await StartPdp();
        var permit = new Permit("test-only", pdp: server.Url, raiseErrors: true);

        await permit.BulkCheck(Queries, Shared);
        Assert.Equal(ExpectedContexts, SentContexts(server));

        await permit.BulkCheck(ObjectQueries, Shared);
        Assert.Equal(ExpectedContexts, SentContexts(server));

        await permit.BulkCheckVerbose(ObjectQueries, Shared);
        Assert.Equal(ExpectedContexts, SentContexts(server));
    }

    [Fact]
    public async Task EachCheckSendsItsOwnContextWithoutASharedContext()
    {
        await using var server = await StartPdp();
        var permit = new Permit("test-only", pdp: server.Url, raiseErrors: true);
        string[] expected = ["{}", """{"region":"us"}""", """{"device":"phone"}""", "{}"];

        await permit.BulkCheck(Queries);
        Assert.Equal(expected, SentContexts(server));

        await permit.BulkCheckVerbose(ObjectQueries);
        Assert.Equal(expected, SentContexts(server));
    }

    [Fact]
    public async Task CombiningContextsLeavesTheArgumentsUnchanged()
    {
        await using var server = await StartPdp();
        var permit = new Permit("test-only", pdp: server.Url, raiseErrors: true);
        var shared = Shared;
        var queries = ObjectQueries;

        var results = await permit.BulkCheckVerbose(queries, shared);

        Assert.Equal(Shared, shared);
        Assert.Equal(OwnContexts, queries.Select(query => query.context));
        Assert.Equal(queries, results.Select(result => result.Query));
    }

    private static Task<LocalServer> StartPdp() => LocalServer.Start(
        200, """{"allow":[{"allow":true},{"allow":true},{"allow":true},{"allow":true}]}"""
    );

    private static IEnumerable<string> SentContexts(LocalServer server)
    {
        using var body = JsonDocument.Parse(Assert.Single(server.TakeRequests()).Body);
        return body.RootElement.EnumerateArray()
            .Select(check => check.GetProperty("context"))
            .Select(context => context.Deserialize<SortedDictionary<string, string>>())
            .Select(context => JsonSerializer.Serialize(context))
            .ToList();
    }
}
