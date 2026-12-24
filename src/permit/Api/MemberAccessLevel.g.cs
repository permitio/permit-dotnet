// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ApiKeyCreate"/> or <see cref="ApiKeyRead"/>.</summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct MemberAccessLevel
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public MemberAccessLevel(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>admin</c>.</summary>
    public static MemberAccessLevel Admin { get; } = new("admin");

    /// <summary>The value <c>write</c>.</summary>
    public static MemberAccessLevel Write { get; } = new("write");

    /// <summary>The value <c>read</c>.</summary>
    public static MemberAccessLevel Read { get; } = new("read");

    /// <summary>The value <c>no_access</c>.</summary>
    public static MemberAccessLevel NoAccess { get; } = new("no_access");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static MemberAccessLevel ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, MemberAccessLevel value) =>
        JsonOutput.Text(json, value.Value);
}
