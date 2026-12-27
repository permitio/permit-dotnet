using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

public class RoleAssignmentScenarios(LiveEnvironment live)
{
    private static readonly RoleAssignmentListOptions OfTheUser = new() { Users = ["ra-user"] };

    [Fact]
    public async Task Role_assignments()
    {
        await live.CreateResourceAsync("ra-doc", "read");
        await live.CreateResourceRoleAsync("ra-doc", "ra-viewer", "read");
        await live.CreateRoleAsync("ra-role");
        await live.CreateTenantAsync("ra-tenant");
        await live.CreateUserAsync("ra-user");
        await live.CreateInstanceAsync("ra-doc", "one", "ra-tenant");
        var inTenant = new RoleAssignmentCreate
        {
            User = "ra-user",
            Role = "ra-role",
            Tenant = "ra-tenant",
        };
        var onInstance = inTenant with { Role = "ra-viewer", ResourceInstance = "ra-doc:one" };
        RoleAssignmentRemove[] both =
        [
            new()
            {
                User = "ra-user",
                Role = "ra-role",
                Tenant = "ra-tenant",
            },
            new()
            {
                User = "ra-user",
                Role = "ra-viewer",
                Tenant = "ra-tenant",
                ResourceInstance = "ra-doc:one",
            },
        ];
        var assignments = live.Permit.RoleAssignments;
        await WaitForRolesAsync();

        var created = await assignments.AssignAsync(inTenant);
        Assert.Equal("ra-tenant", created.Tenant);
        // The same assignment again is no error.
        Assert.Equal(created.Id, (await assignments.AssignAsync(inTenant)).Id);
        await assignments.AssignAsync(onInstance);
        await WaitForRolesAsync("ra-role", "ra-viewer");
        var paged = OfTheUser with { PerPage = 1 };
        var all = await assignments.ListAllAsync(paged).Select(found => found.Role).ToListAsync();
        Assert.Equal(["ra-role", "ra-viewer"], all.Order());
        Assert.Equal(2, await assignments.ListAllDetailedAsync(paged).CountAsync());
        var ofResource = OfTheUser with { Resource = "ra-doc" };
        var detailed = Assert.Single((await assignments.ListDetailedAsync(ofResource)).Items);
        Assert.Equal(("ra-viewer", "ra-user"), (detailed.Role.Key, detailed.User.Key));

        await assignments.UnassignAsync(both[0]);
        await assignments.UnassignAsync(both[1]);
        await Assert.ThrowsAsync<PermitNotFoundException>(() => assignments.UnassignAsync(both[0]));
        await WaitForRolesAsync();

        var assigned = await assignments.BulkAssignAsync([inTenant, onInstance]);
        Assert.Equal(2, assigned.AssignmentsCreated);
        await WaitForRolesAsync("ra-role", "ra-viewer");
        Assert.Equal(2, (await assignments.BulkUnassignAsync(both)).AssignmentsRemoved);
        await WaitForRolesAsync();
    }

    [Fact]
    public async Task A_bulk_assignment_creates_a_missing_user_on_request()
    {
        await live.CreateRoleAsync("miss-role");
        await live.CreateTenantAsync("miss-tenant");
        RoleAssignmentCreate[] assignments =
        [
            new()
            {
                User = "miss-user",
                Role = "miss-role",
                Tenant = "miss-tenant",
            },
        ];
        var service = live.Permit.RoleAssignments;
        await Assert.ThrowsAsync<PermitNotFoundException>(() =>
            service.BulkAssignAsync(assignments)
        );
        var report = await service.BulkAssignAsync(assignments, MissingUserPolicy.Create);
        Assert.Equal(1, report.AssignmentsCreated);
        Assert.Equal("miss-user", (await live.Permit.Users.GetAsync("miss-user")).Key);
    }

    private Task<IReadOnlyList<string>> WaitForRolesAsync(params string[] roles) =>
        WaitForAsync(
            $"The roles [{string.Join(", ", roles)}]",
            async () =>
            {
                var page = await live.Permit.RoleAssignments.ListAsync(OfTheUser);
                return [.. page.Items.Select(assignment => assignment.Role)];
            },
            roles
        );
}
