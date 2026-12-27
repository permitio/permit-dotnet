// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ResourceActionGroups.UpdateAsync</c>.</summary>
public sealed record ResourceActionGroupUpdate
{
    /// <summary>The actions.</summary>
    public IReadOnlyList<string>? Actions { get; init; }

    /// <summary>
    /// Optional dictionary of key-value pairs that can be used to store arbitrary metadata about
    /// this action group. To filter a list by them, see <c>ResourceActionGroupListOptions</c>.
    /// </summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>
    /// Removes the attributes. A null <see cref="Attributes"/> alone changes nothing.
    /// </summary>
    public bool ClearAttributes { get; init; }

    /// <summary>
    /// An optional longer description of what this action group represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Removes the description. A null <see cref="Description"/> alone changes nothing.
    /// </summary>
    public bool ClearDescription { get; init; }

    /// <summary>The name of the action group.</summary>
    public string? Name { get; init; }

    internal static void WriteJson(JsonOutput json, ResourceActionGroupUpdate value)
    {
        var fields = json.Object("ResourceActionGroupUpdate");
        fields.Optional("actions", value.Actions, JsonOutput.List<string>(JsonOutput.Text));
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
        new ModelText("ResourceActionGroupUpdate")
            .Add("Actions", Actions)
            .Redact("Attributes", Attributes)
            .AddFlag("ClearAttributes", ClearAttributes)
            .Add("Description", Description)
            .AddFlag("ClearDescription", ClearDescription)
            .Add("Name", Name)
            .ToString();
}
