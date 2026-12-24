using PermitSDK;
using PermitSDK.Api;

internal static class EnvironmentsCalls
{
    public static async Task MakeAsync(EnvironmentsService environments, CancellationToken stop)
    {
        EnvironmentRead copied = await environments.CopyAsync(
            "main",
            "production",
            new EnvironmentCopy { TargetEnvironment = new() { Existing = "staging" } },
            stop
        );
        EnvironmentRead created = await environments.CreateAsync(
            "main",
            new EnvironmentCreate { Key = "staging", Name = "Staging" },
            stop
        );
        await environments.DeleteAsync("main", "production", stop);
        EnvironmentRead read = await environments.GetAsync("main", "production", stop);
        TaskResultEnvironmentRead readCopyResult = await environments.GetCopyResultAsync(
            "main",
            "production",
            "task-1",
            TimeSpan.FromSeconds(10),
            stop
        );
        EnvironmentWithStatistics readStats = await environments.GetStatsAsync(
            "main",
            "production",
            stop
        );
        IAsyncEnumerable<EnvironmentRead> all = environments.ListAllAsync(
            "main",
            new ListOptions(),
            stop
        );
        Page<EnvironmentRead> page = await environments.ListAsync("main", new ListOptions(), stop);
        TaskResultEnvironmentRead startedCopy = await environments.StartCopyAsync(
            "main",
            "production",
            new EnvironmentCopy { TargetEnvironment = new() { Existing = "staging" } },
            TimeSpan.FromSeconds(10),
            stop
        );
        EnvironmentRead updated = await environments.UpdateAsync(
            "main",
            "production",
            new EnvironmentUpdate { Name = "Staging" },
            stop
        );
    }
}
