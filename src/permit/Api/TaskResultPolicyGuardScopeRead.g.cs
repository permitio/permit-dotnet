// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.PolicyGuards.AssociateProjectAsync</c> or
/// <c>permit.PolicyGuards.CreateRuleAsync</c>.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record TaskResultPolicyGuardScopeRead
{
    /// <summary>The error details when the task failed.</summary>
    public ErrorDetails? Error { get; init; }

    /// <summary>The result of the task when the task finished.</summary>
    public PolicyGuardScopeRead? Result { get; init; }

    /// <summary>The status of the task.</summary>
    public TaskResultStatus Status { get; init; }

    /// <summary>The unique id of the task.</summary>
    public string TaskId { get; init; } = "";

    internal static TaskResultPolicyGuardScopeRead ReadJson(JsonInput json)
    {
        var fields = json.Object("TaskResultPolicyGuardScopeRead");
        return new()
        {
            Error = fields.Optional("error", ErrorDetails.ReadJson),
            Result = fields.Optional("result", PolicyGuardScopeRead.ReadJson),
            Status = fields.Required("status", TaskResultStatus.ReadJson),
            TaskId = fields.Required("task_id", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("TaskResultPolicyGuardScopeRead")
            .Add("Error", Error)
            .Add("Result", Result)
            .Add("Status", Status)
            .Add("TaskId", TaskId)
            .ToString();
}
