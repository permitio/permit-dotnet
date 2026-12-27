using System.Text.Json;
using PermitSDK;

/// <summary>The questions of a customer who uses AuthZEN.</summary>
internal static class AuthZen
{
    public static async Task<string> AskAsync()
    {
        var values = new Dictionary<string, object?> { ["level"] = 3, ["office"] = null };
        var anna = new AuthZenSubject("user", "anna") { Properties = values };
        var report = new AuthZenResource("document")
        {
            Id = "report-7",
            Tenant = "acme",
            Properties = values,
        };
        var question = new AuthZenEvaluation(anna, "read", report) { Context = values };
        using Permit permit = new WithAuthZen();
        var authZen = permit.AuthZen;
        var answer = await authZen.EvaluateAsync(question);
        var metadata = await authZen.GetMetadataAsync();
        return $"{answer.Decision}, {answer.Context.Count}, {metadata}";
    }

    private sealed class WithAuthZen : Permit
    {
        public override AuthZenService AuthZen { get; } = new AllowAll();
    }

    private sealed class AllowAll : AuthZenService
    {
        public override Task<AuthZenMetadata> GetMetadataAsync(
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                new AuthZenMetadata
                {
                    PolicyDecisionPoint = "http://localhost:7766",
                    AccessEvaluationEndpoint = "http://localhost:7766/access/v1/evaluation",
                    AccessEvaluationsEndpoint = "http://localhost:7766/access/v1/evaluations",
                    SearchSubjectEndpoint = "http://localhost:7766/access/v1/search/subject",
                    SearchActionEndpoint = "http://localhost:7766/access/v1/search/action",
                    SearchResourceEndpoint = "http://localhost:7766/access/v1/search/resource",
                }
            );

        public override Task<AuthZenDecision> EvaluateAsync(
            AuthZenEvaluation evaluation,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                new AuthZenDecision
                {
                    Decision = evaluation.Resource.Tenant == "acme",
                    Context = new Dictionary<string, JsonElement>(),
                }
            );
    }
}
