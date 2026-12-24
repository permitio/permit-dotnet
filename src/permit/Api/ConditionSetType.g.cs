// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ConditionSetCreate"/> or <see cref="ConditionSetRead"/>.</summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct ConditionSetType
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public ConditionSetType(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>userset</c>.</summary>
    public static ConditionSetType Userset { get; } = new("userset");

    /// <summary>The value <c>resourceset</c>.</summary>
    public static ConditionSetType Resourceset { get; } = new("resourceset");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static ConditionSetType ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, ConditionSetType value) =>
        JsonOutput.Text(json, value.Value);
}
