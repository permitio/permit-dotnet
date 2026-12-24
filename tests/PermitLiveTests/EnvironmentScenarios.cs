using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>
/// The project, its environments and their PDPs. No key of an environment is used twice, and every
/// request names the ID. CI deletes each environment whose key starts with that of the scratch
/// environment.
/// </summary>
public class EnvironmentScenarios(LiveEnvironment live)
{
    [Fact]
    public async Task The_scope_of_an_api_key()
    {
        var scope = await live.Permit.GetScopeAsync();
        Assert.Equal((live.ProjectId, live.Id), (scope.Project, scope.Environment));
    }

    [Fact]
    public async Task The_project_and_the_key_of_the_environment()
    {
        var project = await live.ProjectPermit.Projects.GetAsync(live.ProjectId);
        Assert.Equal(live.ProjectId, project.Id);
        var apiKeys = live.ProjectPermit.ApiKeys;
        var apiKey = await apiKeys.GetEnvironmentKeyAsync(live.ProjectId, live.Id);
        // Not Assert.NotEmpty, whose message can show a part of the key.
        Assert.True(apiKey.Secret?.Reveal().Length > 0);
    }

    [Fact]
    public async Task Environments()
    {
        var environments = live.ProjectPermit.Environments;
        var created = await environments.CreateAsync(live.ProjectId, Child("plain"));
        Assert.Equal(live.ProjectId, created.ProjectId);
        Assert.Equal(created.Key, (await environments.GetAsync(live.ProjectId, created.Id)).Key);
        var paged = new ListOptions { PerPage = 1 };
        Assert.Single((await environments.ListAsync(live.ProjectId, paged)).Items);
        var all = await environments.ListAllAsync(live.ProjectId).ToListAsync();
        Assert.Contains(all, environment => environment.Id == created.Id);
        var update = new EnvironmentUpdate { Description = "Of a live test" };
        var updated = await environments.UpdateAsync(live.ProjectId, created.Id, update);
        Assert.Equal("Of a live test", updated.Description);
        await environments.DeleteAsync(live.ProjectId, created.Id);
        await WaitUntilGoneAsync("the environment", () =>
            environments.GetAsync(live.ProjectId, created.Id)
        );
    }

    [Fact]
    public async Task Copies_of_an_environment()
    {
        var environments = live.ProjectPermit.Environments;
        var copied = await environments.CopyAsync(live.ProjectId, live.Id, CopyTo("copy"));
        Assert.Equal($"{live.Key}-copy", copied.Key);

        var started = await environments.StartCopyAsync(
            live.ProjectId,
            live.Id,
            CopyTo("async-copy")
        );
        var ended = await WaitForAsync(
            "The copy",
            () =>
                environments.GetCopyResultAsync(
                    live.ProjectId,
                    live.Id,
                    started.TaskId,
                    TimeSpan.FromSeconds(5)
                ),
            result => result.Status != TaskResultStatus.Processing
        );
        Assert.Equal(TaskResultStatus.Success, ended.Status);
        Assert.NotNull(ended.Result);
        Assert.Equal($"{live.Key}-async-copy", ended.Result.Key);
        await environments.DeleteAsync(live.ProjectId, copied.Id);
        await environments.DeleteAsync(live.ProjectId, ended.Result.Id);
    }

    [Fact]
    public async Task Pdps_of_the_environment()
    {
        var stats = await live.ProjectPermit.Environments.GetStatsAsync(live.ProjectId, live.Id);
        var id = stats.PdpConfigs[0].Id;
        var pdps = live.Permit.Pdps;
        Assert.Contains((await pdps.ListAsync()).Items, pdp => pdp.Id == id);
        Assert.Contains(await pdps.ListAllAsync().ToListAsync(), pdp => pdp.Id == id);
        var refresh = new PdpDataRefreshRequest { Reason = "A live test" };
        Assert.Contains(id, (await pdps.RefreshAllAsync(refresh)).PdpIds);
        Assert.Equal([id], (await pdps.RefreshAsync(id, refresh)).PdpIds);
    }

    private EnvironmentCreate Child(string name) =>
        new() { Key = $"{live.Key}-{name}", Name = $"{live.Key}-{name}" };

    private EnvironmentCopy CopyTo(string name) =>
        new() { TargetEnvironment = new EnvironmentCopyTarget { NewEnvironment = Child(name) } };
}
