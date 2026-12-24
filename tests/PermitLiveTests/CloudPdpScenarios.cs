namespace PermitLiveTests;

/// <summary>
/// What only the cloud PDP answers. The runs with a PDP container leave out the classes with
/// <c>CloudPdp</c> in their name.
/// </summary>
public class CloudPdpScenarios(LiveEnvironment live)
{
    [Fact]
    public async Task Says_that_only_the_container_lists_local_role_assignments()
    {
        Func<Task>[] calls =
        [
            () => live.Permit.ListLocalRoleAssignmentsAsync(),
            async () => await live.Permit.ListAllLocalRoleAssignmentsAsync().ToListAsync(),
        ];
        foreach (var call in calls)
        {
            var error = await Assert.ThrowsAnyAsync<PermitApiException>(call);
            Assert.Contains(
                "Only the PDP container serves this call. The cloud PDP does not.",
                error.Message,
                StringComparison.Ordinal
            );
        }
    }
}
