// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="ElementsConfigCreate"/>, <see cref="ElementsConfigRead"/> or
/// <see cref="ElementsConfigUpdate"/>.
/// </summary>
/// <remarks>
/// <para>The properties are the values that this version knows. The API can add values, and a new
/// one keeps its text.</para>
/// <para>Early access: the API may change, and this type with it, also in a minor release.</para>
/// </remarks>
public readonly record struct ElementsType
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public ElementsType(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>user_management</c>.</summary>
    public static ElementsType UserManagement { get; } = new("user_management");

    /// <summary>The value <c>audit_log</c>.</summary>
    public static ElementsType AuditLog { get; } = new("audit_log");

    /// <summary>The value <c>approval_flow</c>.</summary>
    public static ElementsType ApprovalFlow { get; } = new("approval_flow");

    /// <summary>The value <c>operation_approval</c>.</summary>
    public static ElementsType OperationApproval { get; } = new("operation_approval");

    /// <summary>The value <c>approval_management</c>.</summary>
    public static ElementsType ApprovalManagement { get; } = new("approval_management");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static ElementsType ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, ElementsType value) =>
        JsonOutput.Text(json, value.Value);
}
