using PermitSDK;

internal static class AuthZenCalls
{
    public static async Task MakeAsync(AuthZenService authZen, CancellationToken stop)
    {
        var context = new Dictionary<string, object?> { ["office"] = 3 };
        var ada = new AuthZenSubject("user", "ada");
        var report = new AuthZenResource("document") { Id = "report-7", Tenant = "acme" };
        IReadOnlyList<AuthZenDecision> decisions = await authZen.BulkEvaluateAsync(
            [new AuthZenEvaluation(ada, "read", report)],
            stop
        );
        AuthZenDecision decision = await authZen.EvaluateAsync(
            new AuthZenEvaluation(ada, "read", report),
            stop
        );
        AuthZenMetadata metadata = await authZen.GetMetadataAsync(stop);
        IReadOnlyList<string> actions = await authZen.SearchActionsAsync(
            ada,
            report,
            context,
            stop
        );
        IReadOnlyList<AuthZenResource> documents = await authZen.SearchResourcesAsync(
            ada,
            "read",
            "document",
            context,
            stop
        );
        IReadOnlyList<AuthZenSubject> readers = await authZen.SearchSubjectsAsync(
            "user",
            "read",
            report,
            context,
            stop
        );
    }
}
