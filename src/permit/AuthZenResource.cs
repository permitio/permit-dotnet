using System.Diagnostics.CodeAnalysis;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// An object or a resource type, in the words of AuthZEN. Name the tenant with
/// <see cref="Tenant"/>: here the client does not add its default tenant.
/// </summary>
/// <remarks>
/// For an evaluation without a tenant, the PDP container ignores the roles that the subject has in
/// a tenant, and can ignore those on the object too. The cloud PDP decides in the tenant
/// <c>default</c>. A resource that <see cref="AuthZenService.SearchResourcesAsync"/> found has no
/// tenant, so name it before an evaluation.
/// </remarks>
/// <example>
/// <code>
/// var document = new AuthZenResource("document") { Id = "report-7", Tenant = "acme" };
/// </code>
/// </example>
public sealed record AuthZenResource
{
    /// <summary>AuthZEN has no field for the tenant. The PDP reads it from this property.</summary>
    private const string TenantProperty = "tenant";

    /// <summary>Creates a resource. Without an <see cref="Id"/> it is the type itself.</summary>
    /// <param name="type">The key of the resource type.</param>
    /// <exception cref="ArgumentException">The type is blank or has a colon.</exception>
    public AuthZenResource(string type) =>
        Type = Resource.CheckType(type, "Set Id to name an object of the type.");

    private AuthZenResource() => Type = "";

    /// <summary>The key of the resource type.</summary>
    public string Type { get; private init; }

    /// <summary>
    /// The key of the object. If it is not set, the question is about the resource type. So null
    /// and a blank text are refused: a key that got lost would change the question.
    /// </summary>
    /// <exception cref="ArgumentException">The key is null or blank.</exception>
    [DisallowNull]
    public string? Id
    {
        get;
        init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(Id));
            field = value;
        }
    }

    /// <summary>
    /// The key of the tenant that the object is in. The PDP counts the roles that the subject has
    /// in this tenant, so take it from your own data and not from a request. The client sends it as
    /// the property <c>tenant</c>.
    /// </summary>
    /// <exception cref="ArgumentException">The key is null or blank.</exception>
    [DisallowNull]
    public string? Tenant
    {
        get;
        init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(Tenant));
            field = value;
        }
    }

    /// <summary>
    /// The properties, which are empty unless they are set. The PDP reads them as the attributes of
    /// the object. A property called <c>tenant</c> is refused: name the tenant with
    /// <see cref="Tenant"/>. Permit uses the name <c>type</c> itself. Do not use it for an
    /// attribute of a resource.
    /// </summary>
    /// <remarks>
    /// The PDP container adds stored attributes as for <see cref="Resource.Attributes"/>. Those of
    /// a resource that a search found are the stored attributes of the object, without one that is
    /// called <c>tenant</c>. The values are of the type <see cref="System.Text.Json.JsonElement"/>,
    /// or null. The cloud PDP does not return the attributes of an object.
    /// </remarks>
    /// <exception cref="ArgumentException">A property is called <c>tenant</c>.</exception>
    public IReadOnlyDictionary<string, object?> Properties
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value, nameof(Properties));
            var copy = Values.CopyNames(value);
            field = copy.ContainsKey(TenantProperty)
                ? throw new ArgumentException(
                    "Leave out the property tenant, and name the tenant with Tenant.",
                    nameof(Properties)
                )
                : copy;
        }
    } = Values.None;

    internal static void WriteJson(JsonOutput json, AuthZenResource value)
    {
        var properties = new Dictionary<string, object?>();
        if (value.Tenant is not null)
        {
            properties.Add(TenantProperty, value.Tenant);
        }
        foreach (var (name, property) in value.Properties)
        {
            properties.Add(name, property);
        }
        var fields = json.Object("AuthZenResource");
        fields.Required("type", value.Type, JsonOutput.Text);
        fields.Optional("id", value.Id, JsonOutput.Text);
        fields.Optional("properties", Values.UnlessEmpty(properties), JsonOutput.AnyObject);
        fields.End();
    }

    /// <summary>Reads a result of a search, which is always an object and not a type.</summary>
    internal static AuthZenResource ReadJson(JsonInput json)
    {
        var fields = json.Object("AuthZenResource");
        var stored = fields.Optional("properties", JsonInput.Values) ?? Values.None;
        return new()
        {
            Type = fields.Required("type", JsonInput.Key),
            Id = fields.Required("id", JsonInput.Key),
            Properties = stored
                .Where(property => property.Key != TenantProperty)
                .ToDictionary(property => property.Key, property => property.Value),
        };
    }

    /// <summary>
    /// Returns the type and the keys for a log. The properties show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AuthZenResource")
            .Add("Type", Type)
            .Add("Id", Id)
            .Add("Tenant", Tenant)
            .Redact("Properties", Values.UnlessEmpty(Properties))
            .ToString();
}
