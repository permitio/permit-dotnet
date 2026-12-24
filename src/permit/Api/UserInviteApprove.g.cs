// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.UserInvites.ApproveAsync</c>.</summary>
public sealed record UserInviteApprove
{
    /// <summary>
    /// The attributes of the user, for attribute-based rules. Permit uses the names <c>roles</c>
    /// and <c>tenants</c> itself. Do not use them for attributes of a user, and pass on only those
    /// claims of a login that your rules need.
    /// </summary>
    /// <remarks>
    /// <para>The attributes of the user.</para>
    /// <para>Null stands for no value.</para>
    /// <para>The client refuses a number of 2^64 or more. Send it as a text.</para>
    /// </remarks>
    public required IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>The email of the user that is being invited.</summary>
    public required string Email { get; init; }

    /// <summary>
    /// The key of the user to create, or of the user that exists already. This is not the key of
    /// the invite.
    /// </summary>
    public required string Key { get; init; }

    internal static void WriteJson(JsonOutput json, UserInviteApprove value)
    {
        var fields = json.Object("UserInviteApprove");
        fields.RequiredOrNull("attributes", value.Attributes, JsonOutput.StoredObject);
        fields.Required("email", value.Email, JsonOutput.Text);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserInviteApprove")
            .Redact("Attributes", Attributes)
            .Redact("Email", Email)
            .Add("Key", Key)
            .ToString();
}
