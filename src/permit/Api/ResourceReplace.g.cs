// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Resources.ReplaceAsync</c>.</summary>
public sealed record ResourceReplace
{
    /// <summary>
    /// Each entry has the key of an action, such as <c>read</c>, and its definition.
    /// </summary>
    /// <remarks>
    /// An actions definition block, typically contained within a resource type definition block.
    /// The actions represent the ways you can interact with a protected resource.
    /// </remarks>
    public required IReadOnlyDictionary<string, ActionBlockEditable> Actions { get; init; }

    /// <summary>
    /// Attributes that each resource of this type defines, and can be used in your ABAC policies.
    /// </summary>
    public IReadOnlyDictionary<string, AttributeBlockEditable>? Attributes { get; init; }

    /// <summary>
    /// An optional longer description of what this resource represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Removes the description. A null <see cref="Description"/> alone changes nothing.
    /// </summary>
    public bool ClearDescription { get; init; }

    /// <summary>The name of the resource.</summary>
    public required string Name { get; init; }

    /// <summary>
    /// Relations to other resources. The key is the relation key, and the value is the related
    /// resource.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Relations { get; init; }

    /// <summary>
    /// Roles defined on this resource. The key is the role name, and the value contains the role
    /// properties such as granted permissions, base roles, etc.
    /// </summary>
    public IReadOnlyDictionary<string, RoleBlockEditable>? Roles { get; init; }

    /// <summary>
    /// Optional dictionary of key-value pairs that can be used to store arbitrary metadata about
    /// this resource. To filter a list by them, see <c>ResourceListOptions</c>.
    /// </summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? TypeAttributes { get; init; }

    /// <summary>
    /// Removes the type attributes. A null <see cref="TypeAttributes"/> alone changes nothing.
    /// </summary>
    public bool ClearTypeAttributes { get; init; }

    /// <summary>
    /// The [URN](https://en.wikipedia.org/wiki/Uniform_Resource_Name) (Uniform Resource Name) of
    /// the resource.
    /// </summary>
    public string? Urn { get; init; }

    internal static void WriteJson(JsonOutput json, ResourceReplace value)
    {
        var fields = json.Object("ResourceReplace");
        fields.Required(
            "actions",
            value.Actions,
            JsonOutput.Map<ActionBlockEditable>(ActionBlockEditable.WriteJson)
        );
        fields.Optional(
            "attributes",
            value.Attributes,
            JsonOutput.Map<AttributeBlockEditable>(AttributeBlockEditable.WriteJson)
        );
        fields.Optional("description", value.Description, value.ClearDescription, JsonOutput.Text);
        fields.Required("name", value.Name, JsonOutput.Text);
        fields.Optional("relations", value.Relations, JsonOutput.Map<string>(JsonOutput.Text));
        fields.Optional(
            "roles",
            value.Roles,
            JsonOutput.Map<RoleBlockEditable>(RoleBlockEditable.WriteJson)
        );
        fields.Optional(
            "type_attributes",
            value.TypeAttributes,
            value.ClearTypeAttributes,
            JsonOutput.StoredObject
        );
        fields.Optional("urn", value.Urn, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceReplace")
            .Add("Actions", Actions)
            .Add("Attributes", Attributes)
            .Add("Description", Description)
            .AddFlag("ClearDescription", ClearDescription)
            .Add("Name", Name)
            .Add("Relations", Relations)
            .Add("Roles", Roles)
            .Redact("TypeAttributes", TypeAttributes)
            .AddFlag("ClearTypeAttributes", ClearTypeAttributes)
            .Add("Urn", Urn)
            .ToString();
}
