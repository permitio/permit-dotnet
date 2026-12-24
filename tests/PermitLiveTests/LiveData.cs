namespace PermitLiveTests;

/// <summary>Creates what a scenario needs before it starts.</summary>
public sealed partial class LiveEnvironment
{
    public const string TenantA = "reports-a";
    public const string TenantB = "reports-b";

    /// <summary>Reads in tenant A, and reads and writes in tenant B.</summary>
    public const string Member = "report-member";

    /// <summary>Reads and writes report:doc-1 of tenant A alone.</summary>
    public const string Owner = "report-owner-of-doc-1";

    /// <summary>Has no role.</summary>
    public const string Stranger = "report-stranger";

    private readonly Lazy<Task> reports;

    public static IReadOnlyDictionary<string, ActionBlockEditable> Actions(params string[] keys) =>
        keys.ToDictionary(key => key, _ => new ActionBlockEditable());

    public Task<ResourceRead> CreateResourceAsync(string key, params string[] actions) =>
        Permit.Resources.CreateAsync(
            new ResourceCreate
            {
                Key = key,
                Name = key,
                Actions = Actions(actions),
            }
        );

    public Task<RoleRead> CreateRoleAsync(string key, params string[] permissions) =>
        Permit.Roles.CreateAsync(
            new RoleCreate
            {
                Key = key,
                Name = key,
                Permissions = permissions,
            }
        );

    public Task CreateResourceRoleAsync(string resource, string key, params string[] actions) =>
        Permit.ResourceRoles.CreateAsync(
            resource,
            new ResourceRoleCreate
            {
                Key = key,
                Name = key,
                Permissions = actions,
            }
        );

    /// <summary>Lets an instance of the resource have a parent of another resource.</summary>
    public Task CreateParentRelationAsync(string resource, string parentResource) =>
        Permit.ResourceRelations.CreateAsync(
            resource,
            new RelationCreate
            {
                Key = "parent",
                Name = "Parent",
                SubjectResource = parentResource,
            }
        );

    public Task CreateInstanceAsync(string resource, string key, string tenant) =>
        Permit.ResourceInstances.CreateAsync(
            new ResourceInstanceCreate
            {
                Resource = resource,
                Key = key,
                Tenant = tenant,
            }
        );

    public Task<TenantRead> CreateTenantAsync(string key) =>
        Permit.Tenants.CreateAsync(new TenantCreate { Key = key, Name = key });

    public Task<UserRead> CreateUserAsync(string key) =>
        Permit.Users.CreateAsync(new UserCreate { Key = key });

    public Task AssignRoleAsync(string user, string role, string tenant, string? instance = null) =>
        Permit.RoleAssignments.AssignAsync(
            new RoleAssignmentCreate
            {
                User = user,
                Role = role,
                Tenant = tenant,
                ResourceInstance = instance,
            }
        );

    /// <summary>Returns the roles of a user in a tenant.</summary>
    public async Task<IReadOnlyList<string>> RolesAsync(string user, string? tenant = null)
    {
        var assignments = Permit.Users.ListAllAssignedRolesAsync(user, tenant);
        return await assignments.Select(assignment => assignment.Role).ToListAsync();
    }

    /// <summary>
    /// Creates the reports that the scenarios about decisions share, so that a run waits only once
    /// for the PDP. Then a decision that is still wrong is a fault.
    /// </summary>
    public Task ReportsAsync() => reports.Value;

    private async Task CreateReportsAsync()
    {
        await CreateResourceAsync("report", "read", "write", "delete");
        await CreateRoleAsync("report-reader", "report:read");
        await CreateRoleAsync("report-writer", "report:read", "report:write");
        await CreateResourceRoleAsync("report", "report-owner", "read", "write");
        // Nobody has a role in the last tenant.
        foreach (var tenant in new[] { TenantA, TenantB, "reports-c" })
        {
            await CreateTenantAsync(tenant);
        }
        foreach (var user in new[] { Member, Owner, Stranger })
        {
            await CreateUserAsync(user);
        }
        await CreateInstanceAsync("report", "doc-1", TenantA);
        await CreateInstanceAsync("report", "doc-2", TenantA);
        await AssignRoleAsync(Member, "report-reader", TenantA);
        await AssignRoleAsync(Member, "report-writer", TenantB);
        await AssignRoleAsync(Owner, "report-owner", TenantA, "report:doc-1");

        var document = new Resource("report") { Key = "doc-1", Tenant = TenantA };
        var inA = new Resource("report") { Tenant = TenantA };
        var inB = new Resource("report") { Tenant = TenantB };
        await WaitForDecisionAsync(Member, "read", inA);
        await WaitForDecisionAsync(Member, "write", inB);
        await WaitForDecisionAsync(Owner, "write", document);
    }

    /// <summary>Waits until the PDP allows what only the data of a scenario allows.</summary>
    public Task WaitForDecisionAsync(string user, string action, Resource resource) =>
        WaitForAsync(
            $"The right of {user} to {action} {resource}",
            () => Permit.CheckAsync(user, action, resource),
            allowed => allowed
        );
}
