// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="ResourceCreate"/>, <see cref="ResourceReplace"/> or
/// <see cref="ResourceUpdate"/>.
/// </summary>
public sealed record ActionBlockEditable
{
    /// <summary>The attributes.</summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>Removes the attributes.</summary>
    public bool ClearAttributes { get; init; }

    /// <summary>
    /// Optional description string explaining what this action represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Removes the description.</summary>
    public bool ClearDescription { get; init; }

    /// <summary>A more descriptive name for the action.</summary>
    public string? Name { get; init; }

    internal static void WriteJson(JsonOutput json, ActionBlockEditable value)
    {
        var fields = json.Object("ActionBlockEditable");
        fields.Optional(
            "attributes",
            value.Attributes,
            value.ClearAttributes,
            JsonOutput.StoredObject
        );
        fields.Optional("description", value.Description, value.ClearDescription, JsonOutput.Text);
        fields.Optional("name", value.Name, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ActionBlockEditable")
            .Redact("Attributes", Attributes)
            .AddFlag("ClearAttributes", ClearAttributes)
            .Add("Description", Description)
            .AddFlag("ClearDescription", ClearDescription)
            .Add("Name", Name)
            .ToString();
}
