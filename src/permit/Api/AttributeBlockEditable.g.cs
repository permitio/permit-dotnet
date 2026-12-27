// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="ResourceCreate"/>, <see cref="ResourceReplace"/> or
/// <see cref="ResourceUpdate"/>.
/// </summary>
public sealed record AttributeBlockEditable
{
    /// <summary>
    /// Optional description string explaining what data this attribute will store.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Removes the description.</summary>
    public bool ClearDescription { get; init; }

    /// <summary>
    /// The type of the attribute: <c>bool</c>, <c>number</c> (ints, floats), <c>time</c> (a
    /// timestamp), <c>string</c>, <c>json</c>, <c>array</c>, <c>object</c> or <c>object_array</c>.
    /// </summary>
    public required AttributeType Type { get; init; }

    internal static void WriteJson(JsonOutput json, AttributeBlockEditable value)
    {
        var fields = json.Object("AttributeBlockEditable");
        fields.Optional("description", value.Description, value.ClearDescription, JsonOutput.Text);
        fields.Required("type", value.Type, AttributeType.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AttributeBlockEditable")
            .Add("Description", Description)
            .AddFlag("ClearDescription", ClearDescription)
            .Add("Type", Type)
            .ToString();
}
