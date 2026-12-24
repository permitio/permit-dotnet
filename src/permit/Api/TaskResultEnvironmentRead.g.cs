// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.Environments.GetCopyResultAsync</c> or
/// <c>permit.Environments.StartCopyAsync</c>.
/// </summary>
public sealed record TaskResultEnvironmentRead
{
    /// <summary>The error details when the task failed.</summary>
    public ErrorDetails? Error { get; init; }

    /// <summary>The result of the task when the task finished.</summary>
    public EnvironmentRead? Result { get; init; }

    /// <summary>The status of the task.</summary>
    public TaskResultStatus Status { get; init; }

    /// <summary>The unique id of the task.</summary>
    public string TaskId { get; init; } = "";

    internal static TaskResultEnvironmentRead ReadJson(JsonInput json)
    {
        var fields = json.Object("TaskResultEnvironmentRead");
        return new()
        {
            Error = fields.Optional("error", ErrorDetails.ReadJson),
            Result = fields.Optional("result", EnvironmentRead.ReadJson),
            Status = fields.Required("status", TaskResultStatus.ReadJson),
            TaskId = fields.Required("task_id", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("TaskResultEnvironmentRead")
            .Add("Error", Error)
            .Add("Result", Result)
            .Add("Status", Status)
            .Add("TaskId", TaskId)
            .ToString();
}
