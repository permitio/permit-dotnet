using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>
/// What only the PDP container serves. The run with the cloud PDP leaves out the classes with
/// <c>ContainerPdp</c> in their name.
/// </summary>
public class ContainerPdpScenarios(LiveEnvironment live)
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task Checks_in_all_tenants()
    {
        await live.ReportsAsync();
        await WaitForAsync(
            "The tenants in which the member reads",
            async () =>
            {
                var tenants = await live.Permit.CheckInAllTenantsAsync(Member, "read", "report");
                return [.. tenants.Select(tenant => tenant.Key)];
            },
            TenantA,
            TenantB
        );
    }

    /// <summary>The cloud PDP can list these tenants too.</summary>
    [Fact]
    public async Task Leaves_out_the_tenants_in_which_a_user_has_no_role()
    {
        const string User = "tenants-user";
        await live.ReportsAsync();
        await live.CreateTenantAsync("tenants-member");
        await live.CreateTenantAsync("tenants-reader");
        await live.CreateUserAsync(User);
        // With this role the API only adds the user to the tenant. The PDP gets it first.
        await live.AssignRoleAsync(User, "__role_tenant_association", "tenants-member");
        await live.AssignRoleAsync(User, "report-reader", "tenants-reader");
        await WaitForAsync(
            "The tenants in which the user has a role",
            async () =>
                [.. (await live.Permit.GetUserTenantsAsync(User)).Select(tenant => tenant.Key)],
            "tenants-reader"
        );

        // The owner has a role on a report, but none in its tenant.
        Assert.Empty(await live.Permit.GetUserTenantsAsync(Owner));
    }

    [Fact]
    public async Task Filters_the_permissions_of_a_user()
    {
        const string Tenant = $"__tenant:{TenantA}";
        const string Document = "report:doc-1";
        await live.ReportsAsync();
        var ofMember = new UserPermissionsQuery(Member);
        UserPermissionsQuery[] withTenant =
        [
            ofMember with
            {
                ResourceTypes = ["__tenant", "report"],
            },
            ofMember with
            {
                Resources = [Tenant, Document],
            },
            ofMember with
            {
                Resources = [Document],
                Tenants = [TenantA],
            },
        ];
        foreach (var query in withTenant)
        {
            await WaitForAsync(
                $"The permissions in the tenant for {query}",
                () => live.Permit.GetUserPermissionsAsync(query),
                found => found.ContainsKey(Tenant)
            );
        }

        // The member may read each report, but only because of a role in the tenant.
        var document = new Resource("report") { Key = "doc-1", Tenant = TenantA };
        Assert.True(await live.Permit.CheckAsync(Member, "read", document));
        var byType = ofMember with { ResourceTypes = ["report"] };
        Assert.Empty(await live.Permit.GetUserPermissionsAsync(byType));
        var byObject = ofMember with { Resources = [Document] };
        Assert.Empty(await live.Permit.GetUserPermissionsAsync(byObject));
    }

    [Fact]
    public async Task Lists_the_role_assignments_in_the_pdp()
    {
        await live.ReportsAsync();
        var ofMember = new LocalRoleAssignmentListOptions { User = Member };
        await WaitForAsync(
            "The role assignments of the member",
            async () =>
            {
                var page = await live.Permit.ListLocalRoleAssignmentsAsync(ofMember);
                return [.. page.Items.Select(TextOf)];
            },
            $"report-reader in {TenantA}",
            $"report-writer in {TenantB}"
        );
        // One on each page, so the client reads several.
        var all = live.Permit.ListAllLocalRoleAssignmentsAsync(ofMember with { PerPage = 1 });
        Assert.Equal(
            [$"report-reader in {TenantA}", $"report-writer in {TenantB}"],
            (await all.ToListAsync()).Select(TextOf).Order()
        );

        static string TextOf(LocalRoleAssignment found) => $"{found.Role} in {found.Tenant}";
    }

    [Fact]
    public async Task Checks_a_url()
    {
        const string Url = "https://app.example.com/reports";
        await live.ReportsAsync();
        var rule = new MappingRule
        {
            HttpMethod = MappingRuleHttpMethod.Get,
            Url = Url,
            Resource = "report",
            Action = "read",
        };
        await live.Permit.ProxyConfigs.CreateAsync(
            new ProxyConfigCreate
            {
                Key = "proxy-reports",
                Name = "Reports",
                Secret = ProxyConfigSecret.Bearer("a-token"),
                MappingRules = [rule],
            }
        );
        await WaitForAsync(
            "The rule of the URL",
            () => live.Permit.CheckUrlAsync(Member, "GET", Url, TenantA),
            allowed => allowed
        );
        Assert.False(await live.Permit.CheckUrlAsync(Stranger, "GET", Url, TenantA));
        Assert.False(await live.Permit.CheckUrlAsync(Member, "DELETE", Url, TenantA));
    }

    [Fact]
    public async Task Writes_instances_through_the_pdp()
    {
        await live.CreateResourceAsync("via-doc", "read");
        await live.CreateResourceAsync("via-folder", "read");
        await live.CreateParentRelationAsync("via-doc", "via-folder");
        await live.CreateTenantAsync("via-tenant");
        var instances = live.PermitViaPdp.ResourceInstances;
        var budget = new ResourceInstanceCreate
        {
            Resource = "via-doc",
            Key = "budget",
            Tenant = "via-tenant",
        };
        var created = await instances.WithWaitForSync(Wait).CreateAsync(budget);
        Assert.Equal(created.Id, (await instances.GetAsync("via-doc:budget")).Id);
        var size = new Dictionary<string, object?> { ["size"] = 3 };
        var updated = await instances
            .WithWaitForSync(Wait, SyncPolicy.Ignore)
            .UpdateAsync("via-doc:budget", new ResourceInstanceUpdate { Attributes = size });
        Assert.Equal(3, updated.Attributes?["size"].GetInt32());

        await live.CreateInstanceAsync("via-folder", "finance", "via-tenant");
        var tuple = new RelationshipTupleCreate
        {
            Subject = "via-folder:finance",
            Relation = "parent",
            ObjectKey = "via-doc:budget",
        };
        var tuples = live.PermitViaPdp.RelationshipTuples.WithWaitForSync(Wait);
        Assert.Equal("via-doc:budget", (await tuples.CreateAsync(tuple)).ObjectKey);

        await instances.DeleteAsync("via-doc:budget");
        await WaitUntilGoneAsync("the budget", () =>
            live.Permit.ResourceInstances.GetAsync("via-doc:budget")
        );
    }

    [Fact]
    public async Task Writes_users_through_the_pdp()
    {
        await live.CreateResourceAsync("sync-doc", "read");
        await live.CreateRoleAsync("sync-reader", "sync-doc:read");
        var permit = live.PermitViaPdp;
        var tenants = permit.Tenants.WithWaitForSync(Wait);
        await tenants.CreateAsync(new TenantCreate { Key = "sync-a", Name = "A" });
        await tenants.CreateAsync(new TenantCreate { Key = "sync-b", Name = "B" });
        var synced = await permit
            .Users.WithWaitForSync(Wait)
            .SyncAsync(new UserCreate { Key = "sync-ann" });
        Assert.True(synced.Created);
        await permit
            .RoleAssignments.WithWaitForSync(Wait)
            .AssignAsync(
                new RoleAssignmentCreate
                {
                    User = "sync-ann",
                    Role = "sync-reader",
                    Tenant = "sync-a",
                }
            );

        // The role itself can take longer than the assignment.
        var inA = new Resource("sync-doc") { Tenant = "sync-a" };
        await live.WaitForDecisionAsync("sync-ann", "read", inA);
        var inB = new Resource("sync-doc") { Tenant = "sync-b" };
        Assert.False(await live.Permit.CheckAsync("sync-ann", "read", inB));
    }
}
