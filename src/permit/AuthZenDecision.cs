using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>The answer of the PDP to an <see cref="AuthZenEvaluation"/>.</summary>
public sealed record AuthZenDecision
{
    /// <summary>True if the PDP allows it, and false if it denies it.</summary>
    public bool Decision { get; init; }

    /// <summary>
    /// What the PDP says about the decision. Without anything it is empty. Do not decide by it:
    /// only <see cref="Decision"/> is the answer.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement> Context { get; init; } = Values.NoElements;

    internal static AuthZenDecision ReadJson(JsonInput json)
    {
        var fields = json.Object("AuthZenDecision");
        return new()
        {
            Decision = fields.Required("decision", JsonInput.Boolean),
            Context = fields.Optional("context", JsonInput.AnyObject) ?? Values.NoElements,
        };
    }

    /// <summary>Returns the decision for a log. The context shows as [REDACTED].</summary>
    public override string ToString() =>
        new ModelText("AuthZenDecision")
            .Add("Decision", Decision)
            .Redact("Context", Context)
            .ToString();
}
