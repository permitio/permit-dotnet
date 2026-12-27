using PermitSDK;
using PermitSDK.Api;

internal static class TenantsCalls
{
    public static async Task MakeAsync(TenantsService tenants, CancellationToken stop)
    {
        UserRead addedUser = await tenants.AddUserAsync(
            "acme",
            new UserCreate { Key = "ada", Email = "ada@example.com" },
            stop
        );
        await tenants.BulkCreateAsync([new TenantCreate { Key = "acme", Name = "Acme" }], stop);
        await tenants.BulkDeleteAsync(["acme"], stop);
        TenantRead created = await tenants.CreateAsync(
            new TenantCreate { Key = "acme", Name = "Acme" },
            stop
        );
        await tenants.DeleteAsync("acme", stop);
        TenantRead read = await tenants.GetAsync("acme", stop);
        IAsyncEnumerable<TenantRead> all = tenants.ListAllAsync(new TenantListOptions(), stop);
        IAsyncEnumerable<UserRead> allTenantUsers = tenants.ListAllTenantUsersAsync(
            "acme",
            new TenantUserListOptions(),
            stop
        );
        Page<TenantRead> page = await tenants.ListAsync(new TenantListOptions(), stop);
        Page<UserRead> pageOfTenantUsers = await tenants.ListTenantUsersAsync(
            "acme",
            new TenantUserListOptions(),
            stop
        );
        await tenants.RemoveUserAsync("acme", "ada", stop);
        TenantRead updated = await tenants.UpdateAsync(
            "acme",
            new TenantUpdate { Name = "Acme" },
            stop
        );
        TenantsService waiting = tenants.WithWaitForSync(TimeSpan.FromSeconds(10), SyncPolicy.Fail);
    }
}
