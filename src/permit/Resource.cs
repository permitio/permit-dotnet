using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The object or the resource type that a question to the PDP is about. A text converts to a
/// resource: <c>document</c> is the type, and <c>document:report-7</c> is an object of it.
/// </summary>
/// <remarks>
/// The PDP already has the roles and the attributes of the object that Permit stores. What is set
/// here counts for this question only.
/// </remarks>
public sealed record Resource
{
    private const string TenantField = "tenant";

    /// <summary>Creates a resource. Without a <see cref="Key"/> it is the type itself.</summary>
    /// <param name="type">The key of the resource type.</param>
    /// <exception cref="ArgumentException">The type is blank or has a colon.</exception>
    public Resource(string type) =>
        Type = CheckType(type, "Set Key to name an object of the type.");

    /// <summary>The key of the resource type.</summary>
    public string Type { get; }

    /// <summary>
    /// The key of the object. If it is not set, the question is about the resource type. So null
    /// and a blank text are refused: a key that got lost would change the question.
    /// </summary>
    /// <exception cref="ArgumentException">The key is null or blank.</exception>
    [DisallowNull]
    public string? Key
    {
        get;
        init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(Key));
            field = value;
        }
    }

    /// <summary>
    /// The key of the tenant that the object is in. The PDP counts the roles that the user has in
    /// this tenant, so take it from your own data and not from a request. If it is not set, the
    /// client uses <see cref="PermitClientOptions.DefaultTenant"/>.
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
    /// Attributes for attribute-based rules. Permit uses the name <c>type</c> itself. Do not use it
    /// for an attribute of a resource.
    /// </summary>
    /// <remarks>
    /// Send a long ID as text, because a long number can lose digits. The PDP container adds the
    /// stored attributes that you leave out. If an attribute is an object in both places, it adds
    /// the stored fields that you leave out, and a null that you send stays null.
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>
    /// Values for custom policy code. A rule that you make in Permit cannot read them, so use
    /// <see cref="Attributes"/> for one. The client adds <c>tenant</c> unless it is there, but not
    /// to a check in all tenants.
    /// </summary>
    public IReadOnlyDictionary<string, object?>? Context { get; init; }

    /// <summary>Converts a text to a resource, as <see cref="FromString"/> does.</summary>
    /// <param name="text">The type, or the type and the key of the object.</param>
    /// <returns>The resource.</returns>
    /// <exception cref="ArgumentException">The type or the key is blank.</exception>
    public static implicit operator Resource(string text) => FromString(text);

    /// <summary>
    /// Returns the resource type <c>document</c> for the text <c>document</c>, and an object of it
    /// for <c>document:report-7</c>. The first colon ends the type, so the key can have others.
    /// </summary>
    /// <param name="text">The type, or the type and the key of the object.</param>
    /// <returns>The resource.</returns>
    /// <exception cref="ArgumentException">The type or the key is blank.</exception>
    public static Resource FromString(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Split(':', 2) is [var type, var key]
            ? new Resource(type) { Key = key }
            : new Resource(text);
    }

    /// <summary>Returns the key of a resource type, and refuses an object in its place.</summary>
    /// <param name="type">The key. It is an argument of the public method.</param>
    /// <param name="advice">What to do instead of a colon.</param>
    /// <param name="name">The name of the argument. The compiler fills it in.</param>
    /// <exception cref="ArgumentException">The key is blank or has a colon.</exception>
    internal static string CheckType(
        string type,
        string advice,
        [CallerArgumentExpression(nameof(type))] string? name = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type, name);
        return type.Contains(':', StringComparison.Ordinal)
            ? throw new ArgumentException($"A resource type has no colon. {advice}", name)
            : type;
    }

    /// <summary>
    /// Returns the resource with its tenant or the default one, and with that tenant in its
    /// context, where custom policy code can read it.
    /// </summary>
    /// <exception cref="ArgumentException">There is no tenant.</exception>
    internal Resource WithTenant(string? defaultTenant)
    {
        var tenant = Tenant
            ?? defaultTenant
            ?? throw new ArgumentException(
                $"A resource of the type {Type} has no tenant, and the client has no default one."
                    + " Set Tenant on the resource, or DefaultTenant in the options."
            );
        var context = new Dictionary<string, object?>(Context ?? Values.None);
        context.TryAdd(TenantField, tenant);
        return this with { Tenant = tenant, Context = context };
    }

    internal static void WriteJson(JsonOutput json, Resource value)
    {
        var fields = json.Object("Resource");
        fields.Required("type", value.Type, JsonOutput.Text);
        fields.Optional("key", value.Key, JsonOutput.Text);
        fields.Optional(TenantField, value.Tenant, JsonOutput.Text);
        fields.Optional("attributes", Values.UnlessEmpty(value.Attributes), JsonOutput.AnyObject);
        fields.Optional("context", Values.UnlessEmpty(value.Context), JsonOutput.AnyObject);
        fields.End();
    }

    /// <summary>
    /// Returns the type and the keys for a log. The attributes and the context show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("Resource")
            .Add("Type", Type)
            .Add("Key", Key)
            .Add("Tenant", Tenant)
            .Redact("Attributes", Attributes)
            .Redact("Context", Context)
            .ToString();
}
