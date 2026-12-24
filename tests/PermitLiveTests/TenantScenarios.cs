using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

public class TenantScenarios(LiveEnvironment live)
{
    [Fact]
    public async Task Tenants()
    {
        const string Key = "ten-acme";
        var tenants = live.Permit.Tenants;
        var acme = new TenantCreate
        {
            Key = Key,
            Name = "Acme",
            Description = "A live test",
            Attributes = new Dictionary<string, object?>
            {
                ["tier"] = "gold",
                ["seats"] = 10,
                ["rate"] = 10.5,
            },
        };
        var created = await tenants.CreateAsync(acme);
        Assert.Equal(live.Id, created.EnvironmentId);
        await Assert.ThrowsAsync<PermitConflictException>(() => tenants.CreateAsync(acme));
        var read = await tenants.GetAsync(Key);
        Assert.Equal(("Acme", "gold"), (read.Name, read.Attributes?["tier"].GetString()));
        Assert.Equal(created.Id, (await tenants.GetAsync(created.Id)).Id);
        var options = new TenantListOptions
        {
            Search = Key,
            Attributes = acme.Attributes,
            IncludeTotalCount = true,
        };
        var page = await WaitForAsync(
            "The tenant in the list",
            () => tenants.ListAsync(options),
            found => found.Items.Count == 1
        );
        Assert.Equal((created.Id, 1L), (page.Items[0].Id, page.TotalCount));

        var update = new TenantUpdate { Name = "Acme Inc", ClearAttributes = true };
        var updated = await tenants.UpdateAsync(Key, update);
        Assert.Equal(("Acme Inc", "A live test"), (updated.Name, updated.Description));
        Assert.Null(updated.Attributes);
        await tenants.DeleteAsync(Key);
        await WaitUntilGoneAsync("the tenant", () => tenants.GetAsync(created.Id));
    }

    [Fact]
    public async Task Users_of_a_tenant()
    {
        const string Tenant = "mem-tenant";
        await live.CreateTenantAsync(Tenant);
        var tenants = live.Permit.Tenants;
        await tenants.AddUserAsync(Tenant, new UserCreate { Key = "mem-ann" });
        await tenants.AddUserAsync(Tenant, new UserCreate { Key = "mem-bob" });
        var search = new TenantUserListOptions { Search = "mem-ann" };
        await WaitForAsync(
            "The user in the tenant",
            async () =>
            {
                var page = await tenants.ListTenantUsersAsync(Tenant, search);
                return [.. page.Items.Select(user => user.Key)];
            },
            "mem-ann"
        );
        var paged = new TenantUserListOptions { PerPage = 1 };
        var all = await tenants
            .ListAllTenantUsersAsync(Tenant, paged)
            .Select(user => user.Key)
            .ToListAsync();
        Assert.Equal(["mem-ann", "mem-bob"], all.Order());
        await tenants.RemoveUserAsync(Tenant, "mem-ann");
        await Assert.ThrowsAsync<PermitNotFoundException>(() =>
            tenants.RemoveUserAsync(Tenant, "mem-ann")
        );
    }

    [Fact]
    public async Task Several_tenants_at_once()
    {
        var tenants = live.Permit.Tenants;
        string[] both = ["bulk-tenant-1", "bulk-tenant-2"];
        await tenants.BulkCreateAsync([
            .. both.Select(key => new TenantCreate { Key = key, Name = key }),
        ]);
        await WaitForTenantsAsync(both);
        await tenants.BulkDeleteAsync(both);
        await WaitForTenantsAsync();

        Task WaitForTenantsAsync(params string[] keys) =>
            WaitForAsync(
                "The change of the tenants",
                async () =>
                    await tenants
                        .ListAllAsync(new TenantListOptions { Search = "bulk-tenant", PerPage = 1 })
                        .Select(tenant => tenant.Key)
                        .ToListAsync(),
                keys
            );
    }
}
