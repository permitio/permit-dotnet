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
public readonly record struct RequestStatus
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public RequestStatus(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>pending</c>.</summary>
    public static RequestStatus Pending { get; } = new("pending");

    /// <summary>The value <c>approved</c>.</summary>
    public static RequestStatus Approved { get; } = new("approved");

    /// <summary>The value <c>denied</c>.</summary>
    public static RequestStatus Denied { get; } = new("denied");

    /// <summary>The value <c>canceled</c>.</summary>
    public static RequestStatus Canceled { get; } = new("canceled");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static RequestStatus ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, RequestStatus value) =>
        JsonOutput.Text(json, value.Value);
}
