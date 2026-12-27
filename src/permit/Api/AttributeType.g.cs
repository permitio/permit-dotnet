// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="AttributeBlockEditable"/>, <see cref="AttributeBlockRead"/>,
/// <see cref="AuditLogResourceAttribute"/> and 3 more.
/// </summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct AttributeType
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public AttributeType(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>bool</c>.</summary>
    public static AttributeType Bool { get; } = new("bool");

    /// <summary>The value <c>number</c>.</summary>
    public static AttributeType Number { get; } = new("number");

    /// <summary>The value <c>string</c>.</summary>
    public static AttributeType String { get; } = new("string");

    /// <summary>The value <c>time</c>.</summary>
    public static AttributeType Time { get; } = new("time");

    /// <summary>The value <c>array</c>.</summary>
    public static AttributeType Array { get; } = new("array");

    /// <summary>The value <c>json</c>.</summary>
    public static AttributeType Json { get; } = new("json");

    /// <summary>The value <c>object</c>.</summary>
    public static AttributeType Object { get; } = new("object");

    /// <summary>The value <c>object_array</c>.</summary>
    public static AttributeType ObjectArray { get; } = new("object_array");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static AttributeType ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, AttributeType value) =>
        JsonOutput.Text(json, value.Value);
}
