// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="UserInTenant"/>.</summary>
public sealed record UserResourceInstanceRole
{
    /// <summary>The resource type which the role is associated with.</summary>
    public string Resource { get; init; } = "";

    /// <summary>The resource instance key which the role is associated with.</summary>
    public string ResourceInstance { get; init; } = "";

    /// <summary>The role key of this resource role.</summary>
    public string Role { get; init; } = "";

    internal static UserResourceInstanceRole ReadJson(JsonInput json)
    {
        var fields = json.Object("UserResourceInstanceRole");
        return new()
        {
            Resource = fields.Required("resource", JsonInput.Text),
            ResourceInstance = fields.Required("resource_instance", JsonInput.Text),
            Role = fields.Required("role", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserResourceInstanceRole")
            .Add("Resource", Resource)
            .Add("ResourceInstance", ResourceInstance)
            .Add("Role", Role)
            .ToString();
}
