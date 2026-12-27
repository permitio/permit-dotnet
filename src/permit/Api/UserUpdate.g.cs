// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Users.UpdateAsync</c>.</summary>
public sealed record UserUpdate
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
    /// Removes the attributes. A null <see cref="Attributes"/> alone changes nothing.
    /// </summary>
    public bool ClearAttributes { get; init; }

    /// <summary>
    /// The email of the user. Two users can have the same one: only the key is unique.
    /// </summary>
    public string? Email { get; init; }

    /// <summary>Removes the email. A null <see cref="Email"/> alone changes nothing.</summary>
    public bool ClearEmail { get; init; }

    /// <summary>First name of the user.</summary>
    public string? FirstName { get; init; }

    /// <summary>
    /// Removes the first name. A null <see cref="FirstName"/> alone changes nothing.
    /// </summary>
    public bool ClearFirstName { get; init; }

    /// <summary>Last name of the user.</summary>
    public string? LastName { get; init; }

    /// <summary>
    /// Removes the last name. A null <see cref="LastName"/> alone changes nothing.
    /// </summary>
    public bool ClearLastName { get; init; }

    internal static void WriteJson(JsonOutput json, UserUpdate value)
    {
        var fields = json.Object("UserUpdate");
        fields.Optional(
            "attributes",
            value.Attributes,
            value.ClearAttributes,
            JsonOutput.StoredObject
        );
        fields.Optional("email", value.Email, value.ClearEmail, JsonOutput.Text);
        fields.Optional("first_name", value.FirstName, value.ClearFirstName, JsonOutput.Text);
        fields.Optional("last_name", value.LastName, value.ClearLastName, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserUpdate")
            .Redact("Attributes", Attributes)
            .AddFlag("ClearAttributes", ClearAttributes)
            .Redact("Email", Email)
            .AddFlag("ClearEmail", ClearEmail)
            .Redact("FirstName", FirstName)
            .AddFlag("ClearFirstName", ClearFirstName)
            .Redact("LastName", LastName)
            .AddFlag("ClearLastName", ClearLastName)
            .ToString();
}
