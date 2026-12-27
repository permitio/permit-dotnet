// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.UserInvites.CreateAsync</c>.</summary>
public sealed record UserInviteCreate
{
    /// <summary>The email of the user that is being invited.</summary>
    public required string Email { get; init; }

    /// <summary>The first name of the user that is being invited.</summary>
    /// <remarks>Null stands for no value.</remarks>
    public required string? FirstName { get; init; }

    /// <summary>
    /// The key of the user that is being invited. When set before approval, only a user JWT
    /// carrying this user key can approve the invite through the Elements approve route; when
    /// unset, the JWT's verified email must match the invite's.
    /// </summary>
    /// <remarks>Null stands for no value.</remarks>
    public required string? Key { get; init; }

    /// <summary>The last name of the user that is being invited.</summary>
    /// <remarks>Null stands for no value.</remarks>
    public required string? LastName { get; init; }

    /// <summary>The resource instance id of the user that is being invited.</summary>
    /// <remarks>Null stands for no value.</remarks>
    public required string? ResourceInstanceId { get; init; }

    /// <summary>The role of the user that is being invited.</summary>
    public required string RoleId { get; init; }

    /// <summary>The status of the user invite.</summary>
    public required UserInviteStatus Status { get; init; }

    /// <summary>The tenant id of the user that is being invited.</summary>
    public required string TenantId { get; init; }

    internal static void WriteJson(JsonOutput json, UserInviteCreate value)
    {
        var fields = json.Object("UserInviteCreate");
        fields.Required("email", value.Email, JsonOutput.Text);
        fields.RequiredOrNull("first_name", value.FirstName, JsonOutput.Text);
        fields.RequiredOrNull("key", value.Key, JsonOutput.Text);
        fields.RequiredOrNull("last_name", value.LastName, JsonOutput.Text);
        fields.RequiredOrNull("resource_instance_id", value.ResourceInstanceId, JsonOutput.Text);
        fields.Required("role_id", value.RoleId, JsonOutput.Text);
        fields.Required("status", value.Status, UserInviteStatus.WriteJson);
        fields.Required("tenant_id", value.TenantId, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserInviteCreate")
            .Redact("Email", Email)
            .Redact("FirstName", FirstName)
            .Add("Key", Key)
            .Redact("LastName", LastName)
            .Add("ResourceInstanceId", ResourceInstanceId)
            .Add("RoleId", RoleId)
            .Add("Status", Status)
            .Add("TenantId", TenantId)
            .ToString();
}
