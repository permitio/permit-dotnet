// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ResourceRoles.CreateAsync</c>.</summary>
public sealed record ResourceRoleCreate
{
    /// <summary>
    /// Optional dictionary of key-value pairs that can be used to store arbitrary metadata about
    /// this role.
    /// </summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>
    /// Optional description string explaining what this role represents, or what permissions are
    /// granted to it.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// List of role keys that define what roles this role extends. In other words: this role will
    /// automatically inherit all the permissions of the given roles in this list.
    /// </summary>
    public IReadOnlyList<string>? ExtendedRoles { get; init; }

    /// <summary>Derived role that inherit will be applied on this role.</summary>
    public DerivedRoleBlockEdit? GrantedTo { get; init; }

    /// <summary>
    /// A URL-friendly name of the role (i.e: slug). You will be able to query later using this key
    /// instead of the id (UUID) of the role.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>The name of the role.</summary>
    public required string Name { get; init; }

    /// <summary>
    /// List of action keys and action group keys that define what actions this role is permitted to
    /// do.
    /// </summary>
    public IReadOnlyList<string>? Permissions { get; init; }

    internal static void WriteJson(JsonOutput json, ResourceRoleCreate value)
    {
        var fields = json.Object("ResourceRoleCreate");
        fields.Optional("attributes", value.Attributes, JsonOutput.StoredObject);
        fields.Optional("description", value.Description, JsonOutput.Text);
        fields.Optional("extends", value.ExtendedRoles, JsonOutput.List<string>(JsonOutput.Text));
        fields.Optional("granted_to", value.GrantedTo, DerivedRoleBlockEdit.WriteJson);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("name", value.Name, JsonOutput.Text);
        fields.Optional("permissions", value.Permissions, JsonOutput.List<string>(JsonOutput.Text));
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceRoleCreate")
            .Redact("Attributes", Attributes)
            .Add("Description", Description)
            .Add("ExtendedRoles", ExtendedRoles)
            .Add("GrantedTo", GrantedTo)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("Permissions", Permissions)
            .ToString();
}
