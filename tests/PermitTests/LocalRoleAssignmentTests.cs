using PermitSDK;

namespace PermitTests;

/// <summary>The role assignments that a PDP container holds.</summary>
public class LocalRoleAssignmentTests
{
    private const string Route = "/local/role_assignments";
    private const string InTenant =
        """{"user":"ada","role":"editor","tenant":"acme","resource_instance":null,"new":1}""";
    private const string OnObject =
        """{"user":"ada","role":"owner","tenant":"acme","resource_instance":"document:a"}""";

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page_with_filters()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{InTenant},{OnObject}]"));
        using var permit = Calls.ClientOf(server);
        var options = new LocalRoleAssignmentListOptions
        {
            Page = 2,
            PerPage = 5,
            User = "a b",
            Role = "editor",
            Tenant = "acme",
            Resource = "document",
            ResourceInstance = "document:a",
        };
        var page = await permit.ListLocalRoleAssignmentsAsync(options, Stop);
        Assert.Equal(
            [
                new LocalRoleAssignment
                {
                    User = "ada",
                    Role = "editor",
                    Tenant = "acme",
                },
                new LocalRoleAssignment
                {
                    User = "ada",
                    Role = "owner",
                    Tenant = "acme",
                    ResourceInstance = "document:a",
                },
            ],
            page.Items
        );
        Assert.Equal(
            [
                "LocalRoleAssignment { User = ada, Role = editor, Tenant = acme }",
                "LocalRoleAssignment { User = ada, Role = owner, Tenant = acme,"
                    + " ResourceInstance = document:a }",
            ],
            page.Items.Select(assignment => assignment.ToString())
        );
        Assert.Equal(2, page.Number);
        Assert.Null(page.TotalCount);
        const string Query =
            "user=a%20b&role=editor&tenant=acme&resource=document&resource_instance=document%3Aa";
        Assert.Equal(
            $"GET {Route}?{Query}&page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages_with_the_filters()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{InTenant}]"),
            RawServer.Status(200, $"[{OnObject}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new LocalRoleAssignmentListOptions { User = "ada" };
        var found = await permit
            .ListAllLocalRoleAssignmentsAsync(options, Stop)
            .Select(assignment => assignment.Role)
            .ToListAsync(Stop);
        Assert.Equal(["editor", "owner"], found);
        Assert.Equal(
            [
                $"GET {Route}?user=ada&page=1&per_page=100 HTTP/1.1",
                $"GET {Route}?user=ada&page=2&per_page=100 HTTP/1.1",
                $"GET {Route}?user=ada&page=3&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Refuses_a_blank_filter()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        LocalRoleAssignmentListOptions[] blank =
        [
            new() { User = "" },
            new() { Role = " " },
            new() { Tenant = "\t" },
            new() { Resource = "" },
            new() { ResourceInstance = " " },
        ];
        foreach (var options in blank)
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                permit.ListLocalRoleAssignmentsAsync(options, Stop)
            );
        }
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Says_that_the_cloud_pdp_does_not_serve_the_call()
    {
        using var server = new RawServer(RawServer.Status(404));
        using var permit = Calls.ClientOf(server);
        Func<Task>[] calls =
        [
            () => permit.ListLocalRoleAssignmentsAsync(null, Stop),
            async () => await permit.ListAllLocalRoleAssignmentsAsync(null, Stop).AnyAsync(Stop),
        ];
        foreach (var call in calls)
        {
            var error = await Assert.ThrowsAsync<PermitNotFoundException>(call);
            Assert.Equal("ListLocalRoleAssignmentsAsync", error.Operation);
            Assert.Contains(
                "Only the PDP container serves this call. The cloud PDP does not.",
                error.Message,
                StringComparison.Ordinal
            );
        }
    }

    [Theory]
    [InlineData("""{"data":null}""", "page.data is null")]
    [InlineData("[null]", "the body[] must be an object")]
    [InlineData("""[{"role":"editor","tenant":"acme"}]""", "LocalRoleAssignment.user is missing")]
    [InlineData("""[{"user":"ada","tenant":"acme"}]""", "LocalRoleAssignment.role is missing")]
    [InlineData("""[{"user":"ada","role":"editor"}]""", "LocalRoleAssignment.tenant is missing")]
    [InlineData(
        """[{"user":"ada","role":"editor","tenant":null}]""",
        "LocalRoleAssignment.tenant is null"
    )]
    [InlineData(
        """[{"user":"a","role":"b","tenant":"c","resource_instance":7}]""",
        "LocalRoleAssignment.resource_instance must be a text"
    )]
    public async Task Another_reply_throws(string body, string problem)
    {
        using var server = new RawServer(RawServer.Status(200, body));
        using var permit = Calls.ClientOf(server);
        var error = await Assert.ThrowsAsync<PermitUnexpectedResponseException>(() =>
            permit.ListLocalRoleAssignmentsAsync(null, Stop)
        );
        Assert.Contains($": {problem}", error.Message, StringComparison.Ordinal);
    }
}
