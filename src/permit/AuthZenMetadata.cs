using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The addresses of the AuthZEN API, as the PDP writes them. Behind a proxy they can differ from
/// the address that the client uses. The client never sends a request to them.
/// </summary>
public sealed record AuthZenMetadata
{
    /// <summary>The address of the PDP.</summary>
    public string PolicyDecisionPoint { get; init; } = "";

    /// <summary>The address for one evaluation.</summary>
    public string AccessEvaluationEndpoint { get; init; } = "";

    /// <summary>The address for several evaluations.</summary>
    public string AccessEvaluationsEndpoint { get; init; } = "";

    /// <summary>The address of the search for subjects.</summary>
    public string SearchSubjectEndpoint { get; init; } = "";

    /// <summary>The address of the search for actions.</summary>
    public string SearchActionEndpoint { get; init; } = "";

    /// <summary>The address of the search for resources.</summary>
    public string SearchResourceEndpoint { get; init; } = "";

    internal static AuthZenMetadata ReadJson(JsonInput json)
    {
        var fields = json.Object("AuthZenMetadata");
        return new()
        {
            PolicyDecisionPoint = fields.Required("policy_decision_point", JsonInput.Text),
            AccessEvaluationEndpoint = fields.Required(
                "access_evaluation_endpoint",
                JsonInput.Text
            ),
            AccessEvaluationsEndpoint = fields.Required(
                "access_evaluations_endpoint",
                JsonInput.Text
            ),
            SearchSubjectEndpoint = fields.Required("search_subject_endpoint", JsonInput.Text),
            SearchActionEndpoint = fields.Required("search_action_endpoint", JsonInput.Text),
            SearchResourceEndpoint = fields.Required("search_resource_endpoint", JsonInput.Text),
        };
    }

    /// <summary>Returns the addresses for a log.</summary>
    public override string ToString() =>
        new ModelText("AuthZenMetadata")
            .Add("PolicyDecisionPoint", PolicyDecisionPoint)
            .Add("AccessEvaluationEndpoint", AccessEvaluationEndpoint)
            .Add("AccessEvaluationsEndpoint", AccessEvaluationsEndpoint)
            .Add("SearchSubjectEndpoint", SearchSubjectEndpoint)
            .Add("SearchActionEndpoint", SearchActionEndpoint)
            .Add("SearchResourceEndpoint", SearchResourceEndpoint)
            .ToString();
}
