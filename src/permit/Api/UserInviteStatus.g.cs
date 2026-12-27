// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="UserInviteCreate"/>, <see cref="UserInviteRead"/> or
/// <see cref="UserInviteUpdate"/>.
/// </summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct UserInviteStatus
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public UserInviteStatus(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>pending</c>.</summary>
    public static UserInviteStatus Pending { get; } = new("pending");

    /// <summary>The value <c>approved</c>.</summary>
    public static UserInviteStatus Approved { get; } = new("approved");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static UserInviteStatus ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, UserInviteStatus value) =>
        JsonOutput.Text(json, value.Value);
}
