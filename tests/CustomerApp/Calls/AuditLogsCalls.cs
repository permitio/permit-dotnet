using PermitSDK;
using PermitSDK.Api;

internal static class AuditLogsCalls
{
    public static async Task MakeAsync(AuditLogsService auditLogs, CancellationToken stop)
    {
        AuditLogDetailedRead read = await auditLogs.GetAsync("log-1", stop);
        IAsyncEnumerable<AuditLogRead> all = auditLogs.ListAllAsync(
            new AuditLogListOptions(),
            stop
        );
        Page<AuditLogRead> page = await auditLogs.ListAsync(new AuditLogListOptions(), stop);
    }
}
