// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ResourceRoles.UpdateAsync</c>.</summary>
public sealed record ResourceRoleUpdate
{
    /// <summary>
    /// Optional dictionary of key-value pairs that can be used to store arbitrary metadata about
    /// this role.
    /// </summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>
    /// Removes the attributes. A null <see cref="Attributes"/> alone changes nothing.
    /// </summary>
    public bool ClearAttributes { get; init; }

    /// <summary>
    /// Optional description string explaining what this role represents, or what permissions are
    /// granted to it.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Removes the description. A null <see cref="Description"/> alone changes nothing.
    /// </summary>
    public bool ClearDescription { get; init; }

    /// <summary>
    /// List of role keys that define what roles this role extends. In other words: this role will
    /// automatically inherit all the permissions of the given roles in this list.
    /// </summary>
    public IReadOnlyList<string>? ExtendedRoles { get; init; }

    /// <summary>Derived role that inherit will be applied on this role.</summary>
    public DerivedRoleBlockEdit? GrantedTo { get; init; }

    /// <summary>
    /// Removes all role derivations of the role. A null <c>GrantedTo</c> alone changes nothing.
    /// </summary>
    public bool ClearGrantedTo { get; init; }

    /// <summary>The name of the role.</summary>
    public string? Name { get; init; }

    /// <summary>
    /// List of action keys and action group keys that define what actions this resource role is
    /// permitted to do.
    /// </summary>
    public IReadOnlyList<string>? Permissions { get; init; }

    internal static void WriteJson(JsonOutput json, ResourceRoleUpdate value)
    {
        var fields = json.Object("ResourceRoleUpdate");
        fields.Optional(
            "attributes",
            value.Attributes,
            value.ClearAttributes,
            JsonOutput.StoredObject
        );
        fields.Optional("description", value.Description, value.ClearDescription, JsonOutput.Text);
        fields.Optional("extends", value.ExtendedRoles, JsonOutput.List<string>(JsonOutput.Text));
        fields.Optional(
            "granted_to",
            value.GrantedTo,
            value.ClearGrantedTo,
            DerivedRoleBlockEdit.WriteJson
        );
        fields.Optional("name", value.Name, JsonOutput.Text);
        fields.Optional("permissions", value.Permissions, JsonOutput.List<string>(JsonOutput.Text));
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceRoleUpdate")
            .Redact("Attributes", Attributes)
            .AddFlag("ClearAttributes", ClearAttributes)
            .Add("Description", Description)
            .AddFlag("ClearDescription", ClearDescription)
            .Add("ExtendedRoles", ExtendedRoles)
            .Add("GrantedTo", GrantedTo)
            .AddFlag("ClearGrantedTo", ClearGrantedTo)
            .Add("Name", Name)
            .Add("Permissions", Permissions)
            .ToString();
}
