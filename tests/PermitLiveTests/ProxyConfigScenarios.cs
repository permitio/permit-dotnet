using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

public class ProxyConfigScenarios(LiveEnvironment live)
{
    [Fact]
    public async Task Proxy_configs()
    {
        const string Key = "proxy-crm";
        const string Header = "X-Api-Key";
        var configs = live.Permit.ProxyConfigs;
        var headers = new Dictionary<string, string> { [Header] = "first-value" };
        var created = await configs.CreateAsync(
            new ProxyConfigCreate
            {
                Key = Key,
                Name = "CRM",
                Secret = ProxyConfigSecret.Headers(headers),
            }
        );
        Assert.Equal(live.Id, created.EnvironmentId);
        var read = await configs.GetAsync(Key);
        Assert.Equal((created.Id, AuthMechanism.Headers), (read.Id, read.AuthMechanism));
        Assert.Equal("first-value", read.Secret?.RevealHeaders()?[Header]);
        var paged = new ListOptions { PerPage = 1 };
        Assert.Single((await configs.ListAsync(paged)).Items);
        var all = await configs.ListAllAsync(paged).ToListAsync();
        Assert.Contains(all, config => config.Id == created.Id);

        var basic = ProxyConfigSecret.Basic("crm", "second-value");
        var update = new ProxyConfigUpdate { Name = "Sales", Secret = basic };
        var updated = await configs.UpdateAsync(Key, update);
        Assert.Equal(("Sales", AuthMechanism.Basic), (updated.Name, updated.AuthMechanism));
        Assert.Equal("crm:second-value", updated.Secret?.RevealText());
        await configs.DeleteAsync(Key);
        await WaitUntilGoneAsync("the config", () => configs.GetAsync(created.Id));
    }
}
