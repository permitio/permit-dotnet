// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.AuditLogs.ListAsync</c>.</summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct AuditLogQueryType
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public AuditLogQueryType(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>check</c>.</summary>
    public static AuditLogQueryType Check { get; } = new("check");

    /// <summary>The value <c>get_user_permissions</c>.</summary>
    public static AuditLogQueryType GetUserPermissions { get; } = new("get_user_permissions");

    /// <summary>The value <c>get_authorized_users</c>.</summary>
    public static AuditLogQueryType GetAuthorizedUsers { get; } = new("get_authorized_users");

    /// <summary>The value <c>none</c>.</summary>
    public static AuditLogQueryType None { get; } = new("none");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static AuditLogQueryType ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, AuditLogQueryType value) =>
        JsonOutput.Text(json, value.Value);
}
