using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>Decisions that the PDP container and the cloud PDP both make.</summary>
public class DecisionScenarios(LiveEnvironment live)
{
    private static readonly Dictionary<string, object?> Context = new() { ["from"] = "test" };

    [Fact]
    public async Task Checks_one_permission()
    {
        await live.ReportsAsync();
        var permit = live.Permit;
        Assert.True(await permit.CheckAsync(Member, "read", In(TenantA), Context));
        Assert.True(await permit.CheckAsync(Owner, "write", Report("doc-1")));
        Assert.False(await permit.CheckAsync(Member, "write", In(TenantA)));
        Assert.False(await permit.CheckAsync(Member, "delete", In(TenantB)));
        Assert.False(await permit.CheckAsync(Owner, "write", Report("doc-2")));
        Assert.False(await permit.CheckAsync(Stranger, "read", In(TenantA)));
    }

    [Fact]
    public async Task Checks_several_permissions()
    {
        await live.ReportsAsync();
        CheckRequest[] checks =
        [
            new(Member, "read", In(TenantA)),
            new(Stranger, "read", In(TenantA)),
            new(Owner, "write", Report("doc-1")) { Context = Context },
        ];
        Assert.Equal([true, false, true], await live.Permit.BulkCheckAsync(checks));
    }

    [Fact]
    public async Task Filters_objects()
    {
        await live.ReportsAsync();
        string[] keys = ["doc-2", "doc-1"];
        Assert.Equal(["doc-1"], await live.Permit.FilterObjectsAsync(Owner, "read", keys, Report));
    }

    [Fact]
    public async Task Lists_the_users_who_may_read()
    {
        await live.ReportsAsync();
        foreach (var context in new[] { null, Context })
        {
            var found = await WaitForAsync(
                "The readers of the report",
                () => live.Permit.GetAuthorizedUsersAsync("read", Report("doc-1"), context),
                users => users.Users.Keys.Order().SequenceEqual(new[] { Member, Owner }.Order())
            );
            Assert.Equal(("report:doc-1", TenantA), (found.Resource, found.Tenant));
            var why = Assert.Single(found.Users[Owner]);
            Assert.Equal(("report:doc-1", "report#report-owner"), (why.Resource, why.Role));
        }
    }

    [Fact]
    public async Task Lists_the_tenants_of_a_user()
    {
        await live.ReportsAsync();
        await WaitForAsync(
            "The tenants of the member",
            async () =>
                [.. (await live.Permit.GetUserTenantsAsync(Member)).Select(tenant => tenant.Key)],
            TenantA,
            TenantB
        );
    }

    [Fact]
    public async Task Lists_the_permissions_of_a_user()
    {
        await live.ReportsAsync();
        const string Tenant = $"__tenant:{TenantA}";
        var ofMember = new UserPermissionsQuery(Member) { Tenants = [TenantA] };
        var inTenant = await WaitForAsync(
            "The permissions of the member",
            () => live.Permit.GetUserPermissionsAsync(ofMember),
            found => found.ContainsKey(Tenant)
        );
        var member = Assert.Single(inTenant).Value;
        Assert.Contains("report:read", member.Permissions);
        Assert.Equal(TenantA, member.Tenant?.Key);
        var ofReports = ofMember with { ResourceTypes = ["__tenant", "report"] };
        await WaitForAsync(
            "The permissions of the member by type",
            () => live.Permit.GetUserPermissionsAsync(ofReports),
            found => found.ContainsKey(Tenant)
        );

        var ofOwner = new UserPermissionsQuery(Owner) { ResourceTypes = ["report"] };
        var onReports = await WaitForAsync(
            "The permissions of the owner",
            () => live.Permit.GetUserPermissionsAsync(ofOwner),
            found => found.ContainsKey("report:doc-1")
        );
        var owner = Assert.Single(onReports).Value;
        Assert.Contains("report:write", owner.Permissions);
        Assert.Equal("doc-1", owner.Resource?.Key);
    }

    [Fact]
    public async Task Finds_the_audit_log_of_a_decision()
    {
        const string User = "audited-user";
        await live.ReportsAsync();
        Assert.False(await live.Permit.CheckAsync(User, "read", In(TenantA)));
        var logs = live.Permit.AuditLogs;
        var ofUser = new AuditLogListOptions { Users = [User] };
        var listed = await WaitForAsync(
            "The audit log",
            () => logs.ListAsync(ofUser),
            page => page.Items.Count > 0
        );
        var id = listed.Items[0].Id;
        // Another list or the get of a log can lag behind the first list.
        await WaitForAsync(
            "The audit log in the list of all",
            async () => await logs.ListAllAsync(ofUser).ToListAsync(),
            all => all.Exists(log => log.Id == id)
        );
        var read = await WaitForAsync(
            "The get of the audit log",
            () => logs.GetAsync(id),
            found => found.Id == id
        );
        Assert.Equal((User, "read", false), (read.UserKey, read.Action, read.Decision));
    }

    private static Resource In(string tenant) => new("report") { Tenant = tenant };

    private static Resource Report(string key) => new("report") { Key = key, Tenant = TenantA };
}
