// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="UserRead"/>.</summary>
public sealed record UserRole
{
    /// <summary>The role that is assigned.</summary>
    public string Role { get; init; } = "";

    /// <summary>The tenant the role is associated with.</summary>
    public string Tenant { get; init; } = "";

    internal static UserRole ReadJson(JsonInput json)
    {
        var fields = json.Object("UserRole");
        return new()
        {
            Role = fields.Required("role", JsonInput.Text),
            Tenant = fields.Required("tenant", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserRole")
            .Add("Role", Role)
            .Add("Tenant", Tenant)
            .ToString();
}
