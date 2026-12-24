using System.Text.Json.Nodes;
using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class RelationshipTuplesServiceTests
{
    private const string Tuples = "/v2/facts/p/e/relationship_tuples";
    private const string Filtered =
        "tenant=t%201&subject=folder%3Af1&relation=parent&object=document%3Ad%261"
        + "&subject_type=folder&object_type=document";

    private const string First =
        """{"object":"document:a","relation":"parent","subject":"folder:f1"}""";
    private const string Second =
        """{"object":"document:b","relation":"owner","subject":"team:x","tenant":"t"}""";

    private static readonly string Tuple = Calls.SampleOf("RelationshipTupleRead");

    private static readonly string Detailed = Calls.SampleOf("RelationshipTupleDetailedRead");

    private static readonly RelationshipTupleListOptions Filters = new()
    {
        Tenant = "t 1",
        Subject = "folder:f1",
        Relation = "parent",
        ObjectKey = "document:d&1",
        SubjectType = "folder",
        ObjectType = "document",
        IncludeTotalCount = true,
    };

    private static readonly RelationshipTupleCreate[] ToCreate =
    [
        new()
        {
            Subject = "folder:f1",
            Relation = "parent",
            ObjectKey = "document:a",
        },
        new()
        {
            Subject = "team:x",
            Relation = "owner",
            ObjectKey = "document:b",
            Tenant = "t",
        },
    ];

    private static readonly RelationshipTupleDelete ToDelete = new()
    {
        Subject = "folder:f1",
        Relation = "parent",
        ObjectKey = "document:a",
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Tuple}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = Filters with { Page = 2, PerPage = 5 };
        var page = await permit.RelationshipTuples.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).ObjectKey);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Tuples}?{Filtered}&include_total_count=true&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Tuple},{Tuple}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = Filters with { IncludeTotalCount = false };
        var tuples = await permit.RelationshipTuples.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, tuples.Count);
        Assert.Equal(
            [
                $"GET {Tuples}?{Filtered}&page=1&per_page=100 HTTP/1.1",
                $"GET {Tuples}?{Filtered}&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    /// <summary>The detailed list always has a total count, and no parameter for it.</summary>
    [Fact]
    public async Task Reads_a_page_with_details()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Detailed}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = Filters with { Page = 2, PerPage = 5 };
        var page = await permit.RelationshipTuples.ListDetailedAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).TenantDetails!.Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Tuples}/detailed?{Filtered}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_details()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Detailed},{Detailed}],\"total_count\":2}}"),
            RawServer.Status(200, "{\"data\":[],\"total_count\":2}")
        );
        using var permit = Calls.ClientOf(server);
        var tuples = await permit
            .RelationshipTuples.ListAllDetailedAsync(Filters, Stop)
            .ToListAsync(Stop);
        Assert.Equal(2, tuples.Count);
        Assert.All(tuples, tuple => Assert.Equal("text", tuple.RelationDetails!.Key));
        Assert.Equal(
            $"GET {Tuples}/detailed?{Filtered}&page=1&per_page=100 HTTP/1.1",
            server.Requests[0].Line
        );
    }

    [Fact]
    public async Task Refuses_a_filter_without_a_value()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        RelationshipTupleListOptions[] blank =
        [
            new() { Tenant = " " },
            new() { Subject = "" },
            new() { Relation = " " },
            new() { ObjectKey = "" },
            new() { SubjectType = " " },
            new() { ObjectType = "" },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.RelationshipTuples.ListAsync(options, Stop)
            );
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.RelationshipTuples.ListDetailedAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task The_details_have_the_exact_attributes()
    {
        const string Subject = """{"odd":9007199254740993,"price":12.30}""";
        const string Target = """{"time":"2026-01-02T03:04:05.120Z","list":[1,{"a":2.0}]}""";
        var tuple = JsonNode.Parse(Detailed)!.AsObject();
        tuple["subject_details"]!["attributes"] = JsonNode.Parse(Subject);
        tuple["object_details"]!["attributes"] = JsonNode.Parse(Target);
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{tuple.ToJsonString()}],\"total_count\":1}}")
        );
        using var permit = Calls.ClientOf(server);
        var page = await permit.RelationshipTuples.ListDetailedAsync(null, Stop);
        Assert.Equal(Subject, TextOf(page.Items[0].SubjectDetails));
        Assert.Equal(Target, TextOf(page.Items[0].ObjectDetails));
    }

    [Fact]
    public async Task Creates_a_tuple()
    {
        using var server = new RawServer(RawServer.Status(200, Tuple));
        using var permit = Calls.ClientOf(server);
        var tuple = await permit.RelationshipTuples.CreateAsync(ToCreate[1], Stop);
        Assert.Equal("text", tuple.Subject);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Tuples} HTTP/1.1", request.Line);
        Assert.Equal(Second, request.Body);
    }

    [Fact]
    public async Task Waits_until_the_pdp_has_the_tuple()
    {
        using var server = new RawServer(RawServer.Status(200, Tuple));
        using var permit = Calls.ClientOf(server, factsViaPdp: true);
        var tuples = permit.RelationshipTuples.WithWaitForSync(
            TimeSpan.FromSeconds(3),
            SyncPolicy.Fail
        );
        await tuples.CreateAsync(ToCreate[0], Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST /facts/relationship_tuples HTTP/1.1", request.Line);
        Assert.Equal("3", request.Header("X-Wait-Timeout"));
        Assert.Equal("fail", request.Header("X-Timeout-Policy"));
    }

    [Fact]
    public async Task Deletes_a_tuple()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.RelationshipTuples.DeleteAsync(ToDelete, Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"DELETE {Tuples} HTTP/1.1", request.Line);
        Assert.Equal(First, request.Body);
    }

    [Fact]
    public async Task Creates_several_tuples()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        await permit.RelationshipTuples.BulkCreateAsync(ToCreate, Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Tuples}/bulk HTTP/1.1", request.Line);
        Assert.Equal($$"""{"operations":[{{First}},{{Second}}]}""", request.Body);
    }

    [Fact]
    public async Task Deletes_several_tuples()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        var other = ToDelete with { ObjectKey = "document:b" };
        await permit.RelationshipTuples.BulkDeleteAsync([ToDelete, other], Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"DELETE {Tuples}/bulk HTTP/1.1", request.Line);
        const string Other =
            """{"object":"document:b","relation":"parent","subject":"folder:f1"}""";
        Assert.Equal($$"""{"idents":[{{First}},{{Other}}]}""", request.Body);
    }

    [Fact]
    public async Task Refuses_a_bulk_call_without_tuples()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            permit.RelationshipTuples.BulkCreateAsync([], Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>(() =>
            permit.RelationshipTuples.BulkDeleteAsync([], Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    /// <summary>
    /// Returns the attributes as JSON, with the text of each value as it was read.
    /// </summary>
    private static string TextOf(ResourceInstanceSummary? instance)
    {
        var members = instance!.Attributes!.Select(member =>
            $"\"{member.Key}\":{member.Value.GetRawText()}"
        );
        return $"{{{string.Join(",", members)}}}";
    }
}
