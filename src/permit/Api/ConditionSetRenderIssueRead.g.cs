// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ConditionSetRead"/>.</summary>
public sealed record ConditionSetRenderIssueRead
{
    /// <summary>
    /// What is wrong: <c>opa_check</c>, OPA refuses the policy generated from the set;
    /// <c>unreadable</c>, the stored conditions of the set, or of one of its parent sets, cannot be
    /// read; <c>portability</c>, its conditions cannot be written as a policy that every PDP can
    /// load; <c>too_large</c>, the set with the conditions of its parent sets is too large to
    /// generate.
    /// </summary>
    public RenderIssueCode Code { get; init; }

    /// <summary>What is wrong, in plain text, at most 1000 characters.</summary>
    public string Message { get; init; } = "";

    /// <summary>
    /// When the issue was first found. A fixed version of the set that is applied ends it.
    /// </summary>
    public DateTimeOffset Since { get; init; }

    internal static ConditionSetRenderIssueRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ConditionSetRenderIssueRead");
        return new()
        {
            Code = fields.Required("code", RenderIssueCode.ReadJson),
            Message = fields.Required("message", JsonInput.Text),
            Since = fields.Required("since", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ConditionSetRenderIssueRead")
            .Add("Code", Code)
            .Add("Message", Message)
            .Add("Since", Since)
            .ToString();
}
