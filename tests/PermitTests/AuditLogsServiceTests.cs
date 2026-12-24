using System.Globalization;
using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class AuditLogsServiceTests
{
    private const string Logs = "/v2/pdps/p/e/audit_logs";
    private const string Log = """
        {"id": "l1", "org_id": "o", "project_id": "p", "env_id": "e", "pdp_config_id": "c1",
         "timestamp": "2026-01-01T00:00:00Z", "decision": false, "user_key": "ann",
         "user_email": "canary@example.com", "action": "read", "resource_type": "document",
         "tenant": "default", "input": {"user": {"attributes": {"plan": "canary"}}},
         "raw_data": {"decision_id": "canary"}, "objects": {}}
        """;

    /// <summary>A filter that got lost would list the decisions about every user.</summary>
    public static TheoryData<AuditLogListOptions> LostFilters =>
        [
            new AuditLogListOptions { PdpId = " " },
            new AuditLogListOptions { Users = [] },
            new AuditLogListOptions { Users = ["ann", ""] },
            new AuditLogListOptions { Resources = [] },
            new AuditLogListOptions { Resources = [" "] },
            new AuditLogListOptions { Tenant = "" },
            new AuditLogListOptions { Action = "" },
            new AuditLogListOptions { QueryType = default(AuditLogQueryType) },
        ];

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Log}],\"total_count\":20000}}")
        );
        using var permit = Calls.ClientOf(server);
        var page = await permit.AuditLogs.ListAsync(cancellationToken: Stop);
        var log = Assert.Single(page.Items);
        Assert.Equal(("l1", "ann", "c1"), (log.Id, log.UserKey, log.PdpConfigId));
        Assert.Equal((1, 20000L), (page.Number, page.TotalCount));
        Assert.False(log.Decision);
        Assert.DoesNotContain("canary", $"{log}", StringComparison.Ordinal);
        Assert.Equal($"GET {Logs}?page=1 HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Sends_every_filter()
    {
        var options = new AuditLogListOptions
        {
            PdpId = "c1",
            Users = ["a b", "bob@example.com"],
            Decision = false,
            Resources = ["document", "folder"],
            Tenant = "t&1",
            Action = "read",
            From = DateTimeOffset.FromUnixTimeSeconds(1767225600),
            To = DateTimeOffset.FromUnixTimeSeconds(1767225660),
            QueryType = AuditLogQueryType.GetUserPermissions,
            Page = 2,
            PerPage = 5,
        };
        Assert.Equal(
            "?pdp_id=c1&users=a%20b&users=bob%40example.com&decision=false"
                + "&resources=document&resources=folder&tenant=t%261&action=read"
                + "&timestamp_from=1767225600&timestamp_to=1767225660"
                + "&query=get_user_permissions&page=2&per_page=5",
            await QueryOfAsync(options)
        );
    }

    [Fact]
    public async Task Can_ask_for_allowed_decisions() =>
        Assert.Equal(
            "?decision=true&page=1",
            await QueryOfAsync(new AuditLogListOptions { Decision = true })
        );

    /// <summary>
    /// The API takes whole seconds, both ends or none, and no 0. The last second is the last one
    /// that a time can have.
    /// </summary>
    [Theory]
    [InlineData("2026-01-01T00:00:00.9Z", "2026-01-01T00:01:00.0000001Z", 1767225600, 1767225661)]
    [InlineData("2026-01-01T02:00:00+02:00", "2026-01-01T00:00:00Z", 1767225600, 1767225600)]
    [InlineData("2026-01-01T00:00:00Z", null, 1767225600, 253402300799)]
    [InlineData(null, "2026-01-01T00:00:00Z", 1, 1767225600)]
    [InlineData("1970-01-01T00:00:00Z", "9999-12-31T23:59:59.9999999Z", 1, 253402300799)]
    [InlineData("0001-01-01T00:00:00Z", "1969-12-31T23:59:59Z", 1, 1)]
    public async Task Sends_both_ends_of_a_time_range(
        string? from,
        string? to,
        long start,
        long end
    )
    {
        var query = await QueryOfAsync(
            new AuditLogListOptions { From = Time(from), To = Time(to) }
        );
        Assert.Equal(
            FormattableString.Invariant($"?timestamp_from={start}&timestamp_to={end}&page=1"),
            query
        );
    }

    [Fact]
    public async Task Refuses_a_range_that_ends_before_it_starts()
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        var start = DateTimeOffset.UnixEpoch.AddYears(56);
        var options = new AuditLogListOptions { From = start, To = start.AddTicks(-1) };
        await Assert.ThrowsAsync<ArgumentException>(() =>
            permit.AuditLogs.ListAsync(options, Stop)
        );
        Assert.Throws<ArgumentException>(() => permit.AuditLogs.ListAllAsync(options, Stop));
        Assert.Equal(0, server.Connections);
    }

    [Theory]
    [MemberData(nameof(LostFilters))]
    public async Task Refuses_a_lost_filter(AuditLogListOptions options)
    {
        using var server = new RawServer(RawServer.Status(200, "[]"));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            permit.AuditLogs.ListAsync(options, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Fact]
    public async Task Reads_all_pages()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Log}],\"total_count\":1}}"),
            RawServer.Status(200, "{\"data\":[],\"total_count\":1}")
        );
        using var permit = Calls.ClientOf(server);
        var options = new AuditLogListOptions { Tenant = "acme", PerPage = 1 };
        var logs = await permit.AuditLogs.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal("l1", Assert.Single(logs).Id);
        Assert.Equal(
            $"GET {Logs}?tenant=acme&page=2&per_page=1 HTTP/1.1",
            server.Requests[^1].Line
        );
    }

    /// <summary>
    /// New audit logs move the others to later pages. A page can then have only logs that the loop
    /// has returned, with another count or with the same one, and older logs can follow it.
    /// </summary>
    [Fact]
    public async Task Returns_no_audit_log_twice_and_reads_on_after_repeated_pages()
    {
        string[] pages =
        [
            PageOf(3, "l1", "l2"),
            PageOf(5, "l1", "l2"),
            PageOf(5, "l1", "l2"),
            PageOf(6, "l2", "l3"),
            PageOf(6),
        ];
        using var server = new RawServer([
            .. pages.Concat(pages).Select(page => RawServer.Status(200, page)),
        ]);
        using var permit = Calls.ClientOf(server);
        var logs = permit.AuditLogs.ListAllAsync(cancellationToken: Stop).Select(log => log.Id);
        Assert.Equal(["l1", "l2", "l3"], await logs.ToListAsync(Stop));
        Assert.Equal(pages.Length, server.Requests.Count);
        // Another loop knows nothing of the first one.
        Assert.Equal(["l1", "l2", "l3"], await logs.ToListAsync(Stop));
        Assert.Equal(2 * pages.Length, server.Requests.Count);
    }

    [Fact]
    public async Task A_token_for_the_loop_ends_it_without_another_request()
    {
        using var server = new RawServer(
            RawServer.Status(200, PageOf(2, "l1", "l2")),
            RawServer.Status(200, PageOf(2))
        );
        using var permit = Calls.ClientOf(server);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Stop);
        var logs = permit.AuditLogs.ListAllAsync(cancellationToken: Stop);
        List<string> read = [];
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var log in logs.WithCancellation(cancellation.Token))
            {
                read.Add(log.Id);
                await cancellation.CancelAsync();
            }
        });
        Assert.Equal(["l1", "l2"], read);
        Assert.Single(server.Requests);
    }

    /// <summary>The API refuses a page that ends after the first 10,000 audit logs.</summary>
    [Fact]
    public async Task Reads_all_pages_up_to_the_limit_of_the_api()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"{{\"data\":[{Log}],\"total_count\":20000}}"),
            RawServer.Status(400, """{"error_code": "MAX_NUMBER_OF_RESULTS"}""")
        );
        using var permit = Calls.ClientOf(server);
        var options = new AuditLogListOptions { Tenant = "acme" };
        List<string> read = [];
        var error = await Assert.ThrowsAsync<PermitApiException>(async () =>
        {
            await foreach (var log in permit.AuditLogs.ListAllAsync(options, Stop))
            {
                read.Add(log.Id);
            }
        });
        Assert.Equal(400, error.StatusCode);
        Assert.Equal(["l1"], read);
        Assert.Equal(
            [
                $"GET {Logs}?tenant=acme&page=1&per_page=100 HTTP/1.1",
                $"GET {Logs}?tenant=acme&page=2&per_page=100 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    [Fact]
    public async Task Reads_an_audit_log_with_its_decision_log()
    {
        using var server = new RawServer(RawServer.Status(200, Log));
        using var permit = Calls.ClientOf(server);
        var log = await permit.AuditLogs.GetAsync("a b", Stop);
        Assert.Equal("l1", log.Id);
        Assert.Equal("canary", log.RawData["decision_id"].GetString());
        Assert.DoesNotContain("canary", $"{log}", StringComparison.Ordinal);
        Assert.Equal($"GET {Logs}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public void The_text_of_the_options_hides_the_users()
    {
        var options = new AuditLogListOptions
        {
            Users = ["canary@example.com"],
            Decision = false,
            Resources = ["document"],
            From = DateTimeOffset.UnixEpoch,
            QueryType = AuditLogQueryType.None,
        };
        Assert.Equal(
            "AuditLogListOptions { Page = 1, Users = [REDACTED], Decision = False, "
                + "Resources = [document], From = 1970-01-01T00:00:00.0000000+00:00, "
                + "QueryType = none }",
            $"{options}"
        );
    }

    private static string PageOf(int count, params string[] ids)
    {
        var logs = ids.Select(id => Log.Replace("\"l1\"", $"\"{id}\"", StringComparison.Ordinal));
        return FormattableString.Invariant(
            $"{{\"data\": [{string.Join(',', logs)}], \"total_count\": {count}}}"
        );
    }

    private static DateTimeOffset? Time(string? text) =>
        text is null ? null : DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);

    /// <summary>Returns the query that a list sends for its options.</summary>
    private static async Task<string> QueryOfAsync(AuditLogListOptions options)
    {
        using var server = new RawServer(RawServer.Status(200, """{"data": []}"""));
        using var permit = Calls.ClientOf(server);
        Assert.Empty((await permit.AuditLogs.ListAsync(options, Stop)).Items);
        var line = Assert.Single(server.Requests).Line;
        Assert.StartsWith($"GET {Logs}?", line, StringComparison.Ordinal);
        return line.Split(' ')[1][Logs.Length..];
    }
}
