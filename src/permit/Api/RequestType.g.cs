// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="AccessRequestListItem"/>, <see cref="AccessRequestRead"/>,
/// <see cref="OperationApprovalListItem"/> and 1 more.
/// </summary>
/// <remarks>
/// <para>The properties are the values that this version knows. The API can add values, and a new
/// one keeps its text.</para>
/// <para>Early access: the API may change, and this type with it, also in a minor release.</para>
/// </remarks>
public readonly record struct RequestType
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public RequestType(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>access_request</c>.</summary>
    public static RequestType AccessRequest { get; } = new("access_request");

    /// <summary>The value <c>operation_approval</c>.</summary>
    public static RequestType OperationApproval { get; } = new("operation_approval");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static RequestType ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, RequestType value) =>
        JsonOutput.Text(json, value.Value);
}
