using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>A role assignment that the PDP container holds.</summary>
public sealed record LocalRoleAssignment
{
    /// <summary>The key of the user.</summary>
    public string User { get; init; } = "";

    /// <summary>The key of the role.</summary>
    public string Role { get; init; } = "";

    /// <summary>The key of the tenant.</summary>
    public string Tenant { get; init; } = "";

    /// <summary>
    /// The object that the role is assigned on, such as <c>document:report-7</c>, or null for a
    /// role in the tenant.
    /// </summary>
    public string? ResourceInstance { get; init; }

    internal static LocalRoleAssignment ReadJson(JsonInput json)
    {
        var fields = json.Object("LocalRoleAssignment");
        return new()
        {
            User = fields.Required("user", JsonInput.Text),
            Role = fields.Required("role", JsonInput.Text),
            Tenant = fields.Required("tenant", JsonInput.Text),
            ResourceInstance = fields.Optional("resource_instance", JsonInput.Text),
        };
    }

    /// <summary>Returns the values for a log.</summary>
    public override string ToString() =>
        new ModelText("LocalRoleAssignment")
            .Add("User", User)
            .Add("Role", Role)
            .Add("Tenant", Tenant)
            .Add("ResourceInstance", ResourceInstance)
            .ToString();
}
