using PermitSDK;
using PermitSDK.Api;

internal static class ProjectsCalls
{
    public static async Task MakeAsync(ProjectsService projects, CancellationToken stop)
    {
        ProjectRead created = await projects.CreateAsync(
            new ProjectCreate { Key = "main", Name = "Main" },
            stop
        );
        await projects.DeleteAsync("main", stop);
        ProjectRead read = await projects.GetAsync("main", stop);
        IAsyncEnumerable<ProjectRead> all = projects.ListAllAsync(new ListOptions(), stop);
        Page<ProjectRead> page = await projects.ListAsync(new ListOptions(), stop);
        ProjectRead updated = await projects.UpdateAsync(
            "main",
            new ProjectUpdate { Name = "Main" },
            stop
        );
    }
}
