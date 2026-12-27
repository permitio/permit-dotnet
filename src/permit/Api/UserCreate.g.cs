// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.Tenants.AddUserAsync</c>, <c>permit.Users.BulkCreateAsync</c>,
/// <c>permit.Users.BulkReplaceAsync</c> and 2 more.
/// </summary>
public sealed record UserCreate
{
    /// <summary>
    /// The attributes of the user, for attribute-based rules. Permit uses the names <c>roles</c>
    /// and <c>tenants</c> itself. Do not use them for attributes of a user, and pass on only those
    /// claims of a login that your rules need.
    /// </summary>
    /// <remarks>
    /// <para>Arbitrary user attributes that will be used to enforce attribute-based access control
    /// policies.</para>
    /// <para>The client refuses a number of 2^64 or more. Send it as a text.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>
    /// The email of the user. Two users can have the same one: only the key is unique.
    /// </summary>
    public string? Email { get; init; }

    /// <summary>First name of the user.</summary>
    public string? FirstName { get; init; }

    /// <summary>A unique id by which Permit will identify the user for permission checks.</summary>
    public required string Key { get; init; }

    /// <summary>Last name of the user.</summary>
    public string? LastName { get; init; }

    /// <summary>
    /// An assignment on a resource instance that does not exist needs the key of a tenant. The API
    /// does not take an ID of the tenant here, and answers with status 400 if there is no tenant.
    /// </summary>
    /// <remarks>List of roles to assign to the user in the environment.</remarks>
    public IReadOnlyList<UserRoleCreate>? RoleAssignments { get; init; }

    internal static void WriteJson(JsonOutput json, UserCreate value)
    {
        var fields = json.Object("UserCreate");
        fields.Optional("attributes", value.Attributes, JsonOutput.StoredObject);
        fields.Optional("email", value.Email, JsonOutput.Text);
        fields.Optional("first_name", value.FirstName, JsonOutput.Text);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Optional("last_name", value.LastName, JsonOutput.Text);
        fields.Optional(
            "role_assignments",
            value.RoleAssignments,
            JsonOutput.List<UserRoleCreate>(UserRoleCreate.WriteJson)
        );
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserCreate")
            .Redact("Attributes", Attributes)
            .Redact("Email", Email)
            .Redact("FirstName", FirstName)
            .Add("Key", Key)
            .Redact("LastName", LastName)
            .Add("RoleAssignments", RoleAssignments)
            .ToString();
}
