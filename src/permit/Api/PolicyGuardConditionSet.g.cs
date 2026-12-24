// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="PolicyGuardRuleCreate"/>, <see cref="PolicyGuardRuleItem"/> or
/// <see cref="PolicyGuardRuleRead"/>.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record PolicyGuardConditionSet
{
    /// <summary>
    /// Only the name of the attribute, such as <c>team</c>, and not <c>user.team</c> or
    /// <c>resource.team</c>.
    /// </summary>
    /// <remarks>The attribute of the condition set.</remarks>
    public required string Attribute { get; init; }

    /// <summary>The key of the condition set.</summary>
    public required string Key { get; init; }

    /// <summary>An operator of a condition set, such as <c>equals</c>.</summary>
    /// <remarks>The operator of the condition set.</remarks>
    public required string Operator { get; init; }

    /// <summary>The text that the operator compares the attribute with.</summary>
    /// <remarks>The value of the condition set.</remarks>
    public required string Value { get; init; }

    internal static PolicyGuardConditionSet ReadJson(JsonInput json)
    {
        var fields = json.Object("PolicyGuardConditionSet");
        return new()
        {
            Attribute = fields.Required("attribute", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Operator = fields.Required("operator", JsonInput.Text),
            Value = fields.Required("value", JsonInput.Text),
        };
    }

    internal static void WriteJson(JsonOutput json, PolicyGuardConditionSet value)
    {
        var fields = json.Object("PolicyGuardConditionSet");
        fields.Required("attribute", value.Attribute, JsonOutput.Text);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("operator", value.Operator, JsonOutput.Text);
        fields.Required("value", value.Value, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("PolicyGuardConditionSet")
            .Add("Attribute", Attribute)
            .Add("Key", Key)
            .Add("Operator", Operator)
            .Add("Value", Value)
            .ToString();
}
