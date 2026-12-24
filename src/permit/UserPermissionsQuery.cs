using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Which permissions of a user to list. Without a filter, the PDP lists all of them.
/// </summary>
public sealed record UserPermissionsQuery
{
    /// <summary>Creates a query for all permissions of a user.</summary>
    /// <param name="user">The user, or the key of the user.</param>
    public UserPermissionsQuery(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        User = user;
    }

    /// <summary>The user.</summary>
    public User User { get; }

    /// <summary>
    /// The keys of the tenants, or null for every tenant. Before you use an entry for one tenant,
    /// compare its <see cref="ObjectPermissions.Tenant"/> with it.
    /// </summary>
    /// <exception cref="ArgumentException">The list is empty, or a key is blank.</exception>
    public IReadOnlyList<string>? Tenants
    {
        get;
        init => field = Copy(value, nameof(Tenants));
    }

    /// <summary>
    /// The objects, each with its type, such as <c>document:report-7</c>, or null for every object.
    /// To keep what the roles in a tenant allow, add the tenant too. It is an object of the type
    /// <c>__tenant</c>, such as <c>__tenant:acme</c>. Give at least one object that is not a
    /// tenant. To choose by tenant, use <see cref="Tenants"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The list is empty, or a text is blank.</exception>
    public IReadOnlyList<string>? Resources
    {
        get;
        init => field = Copy(value, nameof(Resources));
    }

    /// <summary>
    /// The keys of the resource types, or null for every type. To keep what the roles in a tenant
    /// allow, add the type <c>__tenant</c>, which stands for the tenants.
    /// </summary>
    /// <exception cref="ArgumentException">The list is empty, or a key is blank.</exception>
    public IReadOnlyList<string>? ResourceTypes
    {
        get;
        init => field = Copy(value, nameof(ResourceTypes));
    }

    /// <summary>
    /// Values for the PDP. They are merged with <see cref="PermitClientOptions.Context"/>, and win
    /// over it. A rule that you make in Permit cannot read them.
    /// </summary>
    public IReadOnlyDictionary<string, object?>? Context { get; init; }

    internal static void WriteJson(JsonOutput json, UserPermissionsQuery value)
    {
        var texts = JsonOutput.List<string>(JsonOutput.Text);
        var fields = json.Object("UserPermissionsQuery");
        fields.Required("user", value.User, User.WriteJson);
        fields.Optional("tenants", value.Tenants, texts);
        fields.Optional("resources", value.Resources, texts);
        fields.Optional("resource_types", value.ResourceTypes, texts);
        fields.Optional("context", Values.UnlessEmpty(value.Context), JsonOutput.AnyObject);
        fields.End();
    }

    /// <summary>
    /// Returns the query for a log. Personal data, attributes and the context show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("UserPermissionsQuery")
            .Add("User", User)
            .Add("Tenants", Tenants)
            .Add("Resources", Resources)
            .Add("ResourceTypes", ResourceTypes)
            .Redact("Context", Context)
            .ToString();

    private static IReadOnlyList<string>? Copy(IReadOnlyList<string>? filter, string name)
    {
        if (filter is null)
        {
            return null;
        }
        IReadOnlyList<string> keys = [.. filter];
        return keys.Count > 0 && !keys.Any(string.IsNullOrWhiteSpace)
            ? keys
            : throw new ArgumentException(
                "The filter is empty or has a blank key. Leave it out only to list everything. If"
                    + " nothing may be listed, do not make the call.",
                name
            );
    }
}
