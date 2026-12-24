using System.Text.Json;
using System.Text.Json.Nodes;
using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ResourceInstancesServiceTests
{
    private const string Instances = "/v2/facts/p/e/resource_instances";
    private const string Bulk = "/v2/facts/p/e/bulk/resource_instances";
    private const string Filtered = "tenant=t%201&resource=document&search=a%26b&search=c";

    /// <summary>
    /// Values that change easily: integers that a double cannot hold, numbers with a digit too many
    /// for it, and a text that looks like a time.
    /// </summary>
    private const string Attributes = """
        {"max":9223372036854775807,"min":-9223372036854775808,"odd":9007199254740993,
        "price":12.30,"small":1.5E-7,"long":0.1234567890123456789,"flag":true,"none":null,
        "time":"2026-01-02T03:04:05.120+02:00","text":"a \"b\"","number":"007",
        "list":[1,[],{"b":{},"a":[null,false,2.0]}]}
        """;

    private static readonly string Exact = Attributes.ReplaceLineEndings("");

    private static readonly string Instance = Calls.SampleOf("ResourceInstanceRead");

    private static readonly string Detailed = Calls.SampleOf("ResourceInstanceDetailedRead");

    private static readonly ResourceInstanceListOptions Filters = new()
    {
        Tenant = "t 1",
        Resource = "document",
        Search = ["a&b", "c"],
        IncludeTotalCount = true,
    };

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Instance}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = Filters with { Page = 2, PerPage = 5 };
        var page = await permit.ResourceInstances.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Instances}?{Filtered}&include_total_count=true&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Instance},{Instance}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = Filters with { IncludeTotalCount = false };
        var instances = await permit
            .ResourceInstances.ListAllAsync(options, Stop)
            .ToListAsync(Stop);
        Assert.Equal(2, instances.Count);
        Assert.Equal(
            [
                $"GET {Instances}?{Filtered}&page=1&per_page=100 HTTP/1.1",
                $"GET {Instances}?{Filtered}&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    /// <summary>The detailed list always has a total count, and no parameter for it.</summary>
    [Fact]
    public async Task Reads_a_page_with_relationships()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Detailed}],\"total_count\":7}}")
        );
        using var permit = Calls.ClientOf(server);
        var options = Filters with { Page = 2, PerPage = 5 };
        var page = await permit.ResourceInstances.ListDetailedAsync(options, Stop);
        var relationship = Assert.Single(Assert.Single(page.Items).Relationships);
        Assert.Equal("text", relationship.Relation);
        Assert.Equal((2, 7L), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Instances}/detailed?{Filtered}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_relationships()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Detailed},{Detailed}],\"total_count\":2}}"),
            RawServer.Status(200, "{\"data\":[],\"total_count\":2}")
        );
        using var permit = Calls.ClientOf(server);
        var instances = await permit
            .ResourceInstances.ListAllDetailedAsync(Filters, Stop)
            .ToListAsync(Stop);
        Assert.Equal(2, instances.Count);
        Assert.All(instances, instance => Assert.Single(instance.Relationships));
        Assert.Equal(
            $"GET {Instances}/detailed?{Filtered}&page=1&per_page=100 HTTP/1.1",
            server.Requests[0].Line
        );
    }

    [Fact]
    public async Task Refuses_a_filter_without_a_value()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        ResourceInstanceListOptions[] blank =
        [
            new() { Tenant = " " },
            new() { Resource = "" },
            new() { Search = [] },
            new() { Search = ["a", " "] },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.ResourceInstances.ListAsync(options, Stop)
            );
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.ResourceInstances.ListDetailedAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public void Options_show_their_values() =>
        Assert.Equal(
            "ResourceInstanceListOptions { Page = 1, PerPage = 5, Tenant = t 1,"
                + " Resource = document, Search = [a&b, c], IncludeTotalCount = True }",
            (Filters with { PerPage = 5 }).ToString()
        );

    [Fact]
    public async Task Reads_an_instance()
    {
        using var server = new RawServer(RawServer.Status(200, Instance));
        using var permit = Calls.ClientOf(server);
        var instance = await permit.ResourceInstances.GetAsync("document:doc 1", Stop);
        Assert.Equal("text", instance.Key);
        Assert.Equal(
            $"GET {Instances}/document%3Adoc%201 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Creates_an_instance()
    {
        using var server = new RawServer(RawServer.Status(200, Instance));
        using var permit = Calls.ClientOf(server);
        var instance = await permit.ResourceInstances.CreateAsync(
            new ResourceInstanceCreate
            {
                Key = "doc-1",
                Resource = "document",
                Tenant = "t",
                Attributes = new Dictionary<string, object?>
                {
                    ["size"] = long.MaxValue,
                    ["price"] = 12.30m,
                    ["owners"] = new List<string> { "ann" },
                },
            },
            Stop
        );
        Assert.Equal("text", instance.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Instances} HTTP/1.1", request.Line);
        const string Values = """{"size":9223372036854775807,"price":12.30,"owners":["ann"]}""";
        Assert.Equal(
            $$"""{"attributes":{{Values}},"key":"doc-1","resource":"document","tenant":"t"}""",
            request.Body
        );
    }

    [Fact]
    public async Task Updates_an_instance()
    {
        using var server = new RawServer(RawServer.Status(200, Instance));
        using var permit = Calls.ClientOf(server);
        var update = new ResourceInstanceUpdate { ClearAttributes = true };
        var instance = await permit.ResourceInstances.UpdateAsync("document:doc-1", update, Stop);
        Assert.Equal("text", instance.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Instances}/document%3Adoc-1 HTTP/1.1", request.Line);
        Assert.Equal("""{"attributes":null}""", request.Body);
    }

    [Fact]
    public async Task Waits_until_the_pdp_has_the_change()
    {
        using var server = new RawServer(RawServer.Status(200, Instance));
        using var permit = Calls.ClientOf(server, factsViaPdp: true);
        var instances = permit.ResourceInstances.WithWaitForSync(
            TimeSpan.FromSeconds(3),
            SyncPolicy.Fail
        );
        var update = new ResourceInstanceUpdate { ClearAttributes = true };
        await instances.UpdateAsync("document:doc-1", update, Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal("PATCH /facts/resource_instances/document%3Adoc-1 HTTP/1.1", request.Line);
        Assert.Equal("3", request.Header("X-Wait-Timeout"));
        Assert.Equal("fail", request.Header("X-Timeout-Policy"));
    }

    [Fact]
    public async Task Deletes_an_instance()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.ResourceInstances.DeleteAsync("document:doc-1", Stop);
        Assert.Equal(
            $"DELETE {Instances}/document%3Adoc-1 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Replaces_several_instances()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        await permit.ResourceInstances.BulkReplaceAsync(
            [
                new ResourceInstanceCreate
                {
                    Key = "a",
                    Resource = "document",
                    Tenant = "t",
                },
                new ResourceInstanceCreate
                {
                    Key = "b",
                    Resource = "folder",
                    Tenant = "u",
                },
            ],
            Stop
        );
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PUT {Bulk} HTTP/1.1", request.Line);
        const string First = """{"key":"a","resource":"document","tenant":"t"}""";
        const string Second = """{"key":"b","resource":"folder","tenant":"u"}""";
        Assert.Equal($$"""{"operations":[{{First}},{{Second}}]}""", request.Body);
    }

    [Fact]
    public async Task Deletes_several_instances()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        await permit.ResourceInstances.BulkDeleteAsync(["document:a", "folder:b"], Stop);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"DELETE {Bulk} HTTP/1.1", request.Line);
        Assert.Equal("""{"idents":["document:a","folder:b"]}""", request.Body);
    }

    [Fact]
    public async Task Refuses_a_bulk_call_without_instances()
    {
        using var server = new RawServer(RawServer.Status(200, "{}"));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            permit.ResourceInstances.BulkReplaceAsync([], Stop)
        );
        await Assert.ThrowsAsync<ArgumentException>(() =>
            permit.ResourceInstances.BulkDeleteAsync([], Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    /// <summary>
    /// An application that copies attributes from one instance to another must not change them.
    /// </summary>
    [Fact]
    public async Task Attributes_go_back_as_they_came()
    {
        var page = $"{{\"data\":[{{{Fields(Detailed)}}}],\"total_count\":1}}";
        using var server = new RawServer(
            RawServer.Status(200, $"{{{Fields(Instance)}}}"),
            RawServer.Status(200, page),
            RawServer.Status(200, Instance),
            RawServer.Status(200, "{}")
        );
        using var permit = Calls.ClientOf(server);
        var instance = await permit.ResourceInstances.GetAsync("document:a", Stop);
        var details = await permit.ResourceInstances.ListDetailedAsync(null, Stop);
        await permit.ResourceInstances.UpdateAsync(
            "document:b",
            new ResourceInstanceUpdate { Attributes = Copy(instance.Attributes) },
            Stop
        );
        await permit.ResourceInstances.BulkReplaceAsync(
            [
                new ResourceInstanceCreate
                {
                    Key = "c",
                    Resource = "document",
                    Tenant = "t",
                    Attributes = Copy(details.Items[0].Attributes),
                },
            ],
            Stop
        );
        Assert.Equal($"{{\"attributes\":{Exact}}}", server.Requests[2].Body);
        Assert.StartsWith(
            $"{{\"operations\":[{{\"attributes\":{Exact},\"key\":\"c\"",
            server.Requests[3].Body,
            StringComparison.Ordinal
        );
    }

    /// <summary>
    /// Returns the fields of a model, with the exact attributes in place of its own.
    /// </summary>
    private static string Fields(string model)
    {
        var fields = JsonNode.Parse(model)!.AsObject();
        fields.Remove("attributes");
        return $"\"attributes\":{Exact},{fields.ToJsonString()[1..^1]}";
    }

    private static Dictionary<string, object?> Copy(
        IReadOnlyDictionary<string, JsonElement>? attributes
    ) => attributes!.ToDictionary(member => member.Key, member => (object?)member.Value);
}
