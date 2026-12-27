// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.ResourceAttributes.CreateAsync</c> or
/// <c>permit.UserAttributes.CreateAsync</c>.
/// </summary>
public sealed record ResourceAttributeCreate
{
    /// <summary>
    /// An optional longer description of what this attribute represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// A URL-friendly name of the attribute (i.e: slug). You will be able to query later using this
    /// key instead of the id (UUID) of the attribute.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>
    /// The type of the attribute: <c>bool</c>, <c>number</c> (ints, floats), <c>time</c> (a
    /// timestamp), <c>string</c>, <c>json</c>, <c>array</c>, <c>object</c> or <c>object_array</c>.
    /// </summary>
    public required AttributeType Type { get; init; }

    internal static void WriteJson(JsonOutput json, ResourceAttributeCreate value)
    {
        var fields = json.Object("ResourceAttributeCreate");
        fields.Optional("description", value.Description, JsonOutput.Text);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("type", value.Type, AttributeType.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceAttributeCreate")
            .Add("Description", Description)
            .Add("Key", Key)
            .Add("Type", Type)
            .ToString();
}
