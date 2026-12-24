using PermitSDK;

/// <summary>The questions of a customer to the PDP.</summary>
internal static class Decisions
{
    public static async Task<int> CountAsync()
    {
        var values = new Dictionary<string, object?> { ["level"] = 3, ["office"] = null };
        var user = new User("anna")
        {
            Email = "anna@example.com",
            FirstName = "Anna",
            LastName = "Lee",
            Attributes = values,
        };
        var document = new Resource("document")
        {
            Key = "report-7",
            Tenant = "acme",
            Attributes = values,
            Context = values,
        };
        CheckRequest[] checks =
        [
            new CheckRequest(user, "read", document) { Context = values },
            new("anna", "read", "document:report-7"),
        ];
        var query = new UserPermissionsQuery(user)
        {
            Tenants = ["acme"],
            Resources = ["document:report-7"],
            ResourceTypes = ["__tenant", "document"],
            Context = values,
        };
        using Permit permit = new AllowAll();
        bool[] single =
        [
            await permit.CheckAsync("anna", "read", "document"),
            await permit.CheckAsync(user, "read", document, values),
        ];
        var decisions = await permit.BulkCheckAsync(checks);
        string[] keys = ["report-7"];
        var visible = await permit.FilterObjectsAsync("anna", "read", keys, key => new Resource(
            "document"
        )
        {
            Key = key,
        });
        var permissions = await permit.GetUserPermissionsAsync(query);
        var readers = await permit.GetAuthorizedUsersAsync("read", "document:report-7");
        var filters = new LocalRoleAssignmentListOptions
        {
            User = "anna",
            Role = "viewer",
            Tenant = "acme",
            Resource = "document",
            ResourceInstance = "document:report-7",
        };
        var assigned = await permit.ListLocalRoleAssignmentsAsync(filters);
        return single.Length
            + decisions.Count
            + visible.Count
            + permissions.Count
            + readers.Users["anna"].Count
            + assigned.Items.Count;
    }

    private sealed class AllowAll : Permit
    {
        public override Task<bool> CheckAsync(
            User user,
            string action,
            Resource resource,
            IReadOnlyDictionary<string, object?>? context = null,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(true);

        public override Task<IReadOnlyList<bool>> BulkCheckAsync(
            IReadOnlyList<CheckRequest> checks,
            IReadOnlyDictionary<string, object?>? context = null,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<bool>>([.. checks.Select(_ => true)]);

        public override Task<AuthorizedUsers> GetAuthorizedUsersAsync(
            string action,
            Resource resource,
            IReadOnlyDictionary<string, object?>? context = null,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                new AuthorizedUsers
                {
                    Resource = "document:report-7",
                    Tenant = "acme",
                    Users = new Dictionary<string, IReadOnlyList<AuthorizedUserAssignment>>
                    {
                        ["anna"] =
                        [
                            new AuthorizedUserAssignment
                            {
                                User = "anna",
                                Tenant = "acme",
                                Resource = "__tenant:acme",
                                Role = "viewer",
                            },
                        ],
                    },
                }
            );

        public override Task<Page<LocalRoleAssignment>> ListLocalRoleAssignmentsAsync(
            LocalRoleAssignmentListOptions? options = null,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                new Page<LocalRoleAssignment>
                {
                    Items =
                    [
                        new LocalRoleAssignment
                        {
                            User = "anna",
                            Role = "viewer",
                            Tenant = "acme",
                            ResourceInstance = "document:report-7",
                        },
                    ],
                    Number = 1,
                }
            );

        public override Task<
            IReadOnlyDictionary<string, ObjectPermissions>
        > GetUserPermissionsAsync(
            UserPermissionsQuery query,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult<IReadOnlyDictionary<string, ObjectPermissions>>(
                new Dictionary<string, ObjectPermissions>
                {
                    ["document:report-7"] = new ObjectPermissions
                    {
                        Tenant = new TenantDetails { Key = "acme" },
                        Resource = new ResourceDetails { Type = "document", Key = "report-7" },
                        Permissions = ["document:read"],
                        Roles = ["viewer"],
                    },
                }
            );
    }
}
