// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Users.ListAsync</c>.</summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct SearchOperator
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public SearchOperator(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>startswith</c>.</summary>
    public static SearchOperator Startswith { get; } = new("startswith");

    /// <summary>The value <c>endswith</c>.</summary>
    public static SearchOperator Endswith { get; } = new("endswith");

    /// <summary>The value <c>contains</c>.</summary>
    public static SearchOperator Contains { get; } = new("contains");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static SearchOperator ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, SearchOperator value) =>
        JsonOutput.Text(json, value.Value);
}
