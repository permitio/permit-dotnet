// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ResourceActionGroups.CreateAsync</c>.</summary>
public sealed record ResourceActionGroupCreate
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
    /// An optional longer description of what this action group represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// A URL-friendly name of the action group (i.e: slug). You will be able to query later using
    /// this key instead of the id (UUID) of the action group.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>The name of the action group.</summary>
    public required string Name { get; init; }

    internal static void WriteJson(JsonOutput json, ResourceActionGroupCreate value)
    {
        var fields = json.Object("ResourceActionGroupCreate");
        fields.Optional("actions", value.Actions, JsonOutput.List<string>(JsonOutput.Text));
        fields.Optional("attributes", value.Attributes, JsonOutput.StoredObject);
        fields.Optional("description", value.Description, JsonOutput.Text);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("name", value.Name, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceActionGroupCreate")
            .Add("Actions", Actions)
            .Redact("Attributes", Attributes)
            .Add("Description", Description)
            .Add("Key", Key)
            .Add("Name", Name)
            .ToString();
}
