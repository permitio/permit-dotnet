using PermitSDK;
using PermitSDK.Api;

internal static class RoleAssignmentsCalls
{
    public static async Task MakeAsync(
        RoleAssignmentsService roleAssignments,
        CancellationToken stop
    )
    {
        RoleAssignmentRead assigned = await roleAssignments.AssignAsync(
            new RoleAssignmentCreate
            {
                User = "ada",
                Role = "editor",
                Tenant = "acme",
            },
            stop
        );
        BulkRoleAssignmentReport assignedInBulk = await roleAssignments.BulkAssignAsync(
            [
                new RoleAssignmentCreate
                {
                    User = "ada",
                    Role = "editor",
                    Tenant = "acme",
                },
            ],
            MissingUserPolicy.Create,
            stop
        );
        BulkRoleUnassignmentReport unassignedInBulk = await roleAssignments.BulkUnassignAsync(
            [
                new RoleAssignmentRemove
                {
                    User = "ada",
                    Role = "editor",
                    Tenant = "acme",
                },
            ],
            stop
        );
        IAsyncEnumerable<RoleAssignmentRead> all = roleAssignments.ListAllAsync(
            new RoleAssignmentListOptions(),
            stop
        );
        IAsyncEnumerable<RoleAssignmentDetailedRead> allDetailed =
            roleAssignments.ListAllDetailedAsync(new RoleAssignmentListOptions(), stop);
        Page<RoleAssignmentRead> page = await roleAssignments.ListAsync(
            new RoleAssignmentListOptions(),
            stop
        );
        Page<RoleAssignmentDetailedRead> pageOfDetailed = await roleAssignments.ListDetailedAsync(
            new RoleAssignmentListOptions(),
            stop
        );
        await roleAssignments.UnassignAsync(
            new RoleAssignmentRemove
            {
                User = "ada",
                Role = "editor",
                Tenant = "acme",
            },
            stop
        );
        RoleAssignmentsService waiting = roleAssignments.WithWaitForSync(
            TimeSpan.FromSeconds(10),
            SyncPolicy.Fail
        );
    }
}
