// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.ResourceAttributes.UpdateAsync</c> or
/// <c>permit.UserAttributes.UpdateAsync</c>.
/// </summary>
public sealed record ResourceAttributeUpdate
{
    /// <summary>
    /// An optional longer description of what this attribute represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Removes the description. A null <see cref="Description"/> alone changes nothing.
    /// </summary>
    public bool ClearDescription { get; init; }

    /// <summary>
    /// The type of the attribute: <c>bool</c>, <c>number</c> (ints, floats), <c>time</c> (a
    /// timestamp), <c>string</c>, <c>json</c>, <c>array</c>, <c>object</c> or <c>object_array</c>.
    /// </summary>
    public AttributeType? Type { get; init; }

    internal static void WriteJson(JsonOutput json, ResourceAttributeUpdate value)
    {
        var fields = json.Object("ResourceAttributeUpdate");
        fields.Optional("description", value.Description, value.ClearDescription, JsonOutput.Text);
        fields.Optional("type", value.Type, AttributeType.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceAttributeUpdate")
            .Add("Description", Description)
            .AddFlag("ClearDescription", ClearDescription)
            .Add("Type", Type)
            .ToString();
}
