using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Why a user of <see cref="AuthorizedUsers"/> may do the action: a role, or an attribute-based
/// rule.
/// </summary>
public sealed record AuthorizedUserAssignment
{
    /// <summary>The key of the user.</summary>
    public string User { get; init; } = "";

    /// <summary>The key of the tenant that the question was about.</summary>
    public string Tenant { get; init; } = "";

    /// <summary>
    /// What the role is assigned on: an object such as <c>document:report-7</c>, or a tenant such
    /// as <c>__tenant:acme</c>. For an attribute-based rule it is the key of the resource set.
    /// </summary>
    public string Resource { get; init; } = "";

    /// <summary>
    /// The role on an object, such as <c>document#editor</c>, or the role in a tenant. The PDP
    /// container writes a role in a tenant as <c>editor</c>, and the cloud PDP as
    /// <c>__tenant#editor</c>. For an attribute-based rule it is the key of the user set.
    /// </summary>
    public string Role { get; init; } = "";

    internal static AuthorizedUserAssignment ReadJson(JsonInput json)
    {
        var fields = json.Object("AuthorizedUserAssignment");
        return new()
        {
            User = fields.Required("user", JsonInput.Text),
            Tenant = fields.Required("tenant", JsonInput.Text),
            Resource = fields.Required("resource", JsonInput.Text),
            Role = fields.Required("role", JsonInput.Text),
        };
    }

    /// <summary>Returns the values for a log.</summary>
    public override string ToString() =>
        new ModelText("AuthorizedUserAssignment")
            .Add("User", User)
            .Add("Tenant", Tenant)
            .Add("Resource", Resource)
            .Add("Role", Role)
            .ToString();
}
