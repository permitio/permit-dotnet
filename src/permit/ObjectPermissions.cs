using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>What a user may do in one tenant, or on one object.</summary>
public sealed record ObjectPermissions
{
    /// <summary>
    /// The tenant, or the tenant of the object. It is null if the PDP does not name it.
    /// </summary>
    public TenantDetails? Tenant { get; init; }

    /// <summary>
    /// The object, or null for the permissions in a tenant. It can also be null for an object on
    /// which only attribute-based rules allow something.
    /// </summary>
    public ResourceDetails? Resource { get; init; }

    /// <summary>
    /// The permissions, each with its resource type, such as <c>document:read</c>. It is empty if
    /// the roles allow nothing.
    /// </summary>
    public IReadOnlyList<string> Permissions { get; init; } = [];

    /// <summary>
    /// The keys of the roles that the user has in the tenant or on the object. The cloud PDP can
    /// also name <c>tenant-association</c>, which stands for the membership in the tenant.
    /// </summary>
    public IReadOnlyList<string> Roles { get; init; } = [];

    internal static ObjectPermissions ReadJson(JsonInput json)
    {
        var texts = JsonInput.List(JsonInput.Text);
        var fields = json.Object("ObjectPermissions");
        return new()
        {
            Tenant = fields.Optional("tenant", TenantDetails.ReadJson),
            Resource = fields.Optional("resource", ResourceDetails.ReadJson),
            Permissions = fields.Required("permissions", texts),
            Roles = fields.Optional("roles", texts) ?? [],
        };
    }

    /// <summary>Returns the values for a log. Attributes show as [REDACTED].</summary>
    public override string ToString() =>
        new ModelText("ObjectPermissions")
            .Add("Tenant", Tenant)
            .Add("Resource", Resource)
            .Add("Permissions", Permissions)
            .Add("Roles", Roles)
            .ToString();
}
