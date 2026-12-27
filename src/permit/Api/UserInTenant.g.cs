// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="UserRead"/>.</summary>
public sealed record UserInTenant
{
    /// <summary>
    /// Empty, also for a user who has such roles, unless a list of users asks for them with
    /// <c>IncludeResourceInstanceRoles</c>. <c>permit.Users.ListAllAssignedRolesAsync</c> returns
    /// all roles of a user.
    /// </summary>
    public IReadOnlyList<UserResourceInstanceRole> ResourceInstanceRoles { get; init; } = [];

    /// <summary>List of roles assigned to the user in that tenant.</summary>
    public IReadOnlyList<string> Roles { get; init; } = [];

    /// <summary>
    /// The API does not keep it up to date, so it does not say whether the user has signed in.
    /// </summary>
    public UserStatus Status { get; init; }

    /// <summary>The tenant key which the user is associated with.</summary>
    public string Tenant { get; init; } = "";

    internal static UserInTenant ReadJson(JsonInput json)
    {
        var fields = json.Object("UserInTenant");
        return new()
        {
            ResourceInstanceRoles = fields.Optional(
                "resource_instance_roles",
                JsonInput.List(UserResourceInstanceRole.ReadJson)
            ) ?? [],
            Roles = fields.Required("roles", JsonInput.List(JsonInput.Text)),
            Status = fields.Required("status", UserStatus.ReadJson),
            Tenant = fields.Required("tenant", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserInTenant")
            .Add("ResourceInstanceRoles", ResourceInstanceRoles)
            .Add("Roles", Roles)
            .Add("Status", Status)
            .Add("Tenant", Tenant)
            .ToString();
}
