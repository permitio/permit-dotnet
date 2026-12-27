using PermitSDK;
using PermitSDK.Api;

internal static class PermitCalls
{
    public static async Task MakeAsync(Permit permit, CancellationToken stop)
    {
        var context = new Dictionary<string, object?> { ["office"] = 3 };
        var report = new Resource("document") { Key = "report-7", Tenant = "acme" };
        bool allowed = await permit.CheckAsync("ada", "read", report, context, stop);
        IReadOnlyList<bool> decisions = await permit.BulkCheckAsync(
            [new CheckRequest("ada", "read", report)],
            context,
            stop
        );
        IReadOnlyList<Resource> visible = await permit.FilterObjectsAsync(
            "ada",
            "read",
            [report],
            item => item,
            context,
            stop
        );
        IReadOnlyList<TenantDetails> allowedIn = await permit.CheckInAllTenantsAsync(
            "ada",
            "read",
            "document:report-7",
            context,
            stop
        );
        bool allowedUrl = await permit.CheckUrlAsync(
            "ada",
            "GET",
            "https://app.example.com/documents/7",
            "acme",
            context,
            stop
        );
        IReadOnlyDictionary<string, ObjectPermissions> permissions =
            await permit.GetUserPermissionsAsync(new UserPermissionsQuery("ada"), stop);
        User ada = User.FromString("ada");
        IReadOnlyList<TenantDetails> tenants = await permit.GetUserTenantsAsync(ada, context, stop);
        AuthorizedUsers readers = await permit.GetAuthorizedUsersAsync(
            "read",
            report,
            context,
            stop
        );
        IAsyncEnumerable<LocalRoleAssignment> allAssigned = permit.ListAllLocalRoleAssignmentsAsync(
            new LocalRoleAssignmentListOptions(),
            stop
        );
        Page<LocalRoleAssignment> pageOfAssigned = await permit.ListLocalRoleAssignmentsAsync(
            new LocalRoleAssignmentListOptions(),
            stop
        );
        Resource type = Resource.FromString("document");
        Scope scope = await permit.GetScopeAsync(stop);
        Permit staging = permit.WithScope("main", "staging");
        Permit hasty = permit.WithTimeout(TimeSpan.FromSeconds(1));
        hasty.Dispose();
        staging.Dispose();
    }

    public static string ReadSecrets(ApiKeyRead created, ProxyConfigSecret header)
    {
        ProxyConfigSecret[] secrets =
        [
            ProxyConfigSecret.Bearer("synthetic"),
            ProxyConfigSecret.Basic("ada", "synthetic"),
            ProxyConfigSecret.Headers(new Dictionary<string, string> { ["x-key"] = "synthetic" }),
        ];
        string? secret = created.Secret?.Reveal();
        IReadOnlyDictionary<string, string>? headers = header.RevealHeaders();
        return $"{secret}{header.RevealText()}{headers?.Count}{secrets.Length}";
    }
}
