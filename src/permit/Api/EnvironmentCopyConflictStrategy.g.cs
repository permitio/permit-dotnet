// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="EnvironmentCopy"/>.</summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct EnvironmentCopyConflictStrategy
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public EnvironmentCopyConflictStrategy(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>fail</c>.</summary>
    public static EnvironmentCopyConflictStrategy Fail { get; } = new("fail");

    /// <summary>The value <c>overwrite</c>.</summary>
    public static EnvironmentCopyConflictStrategy Overwrite { get; } = new("overwrite");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static EnvironmentCopyConflictStrategy ReadJson(JsonInput json) =>
        new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, EnvironmentCopyConflictStrategy value) =>
        JsonOutput.Text(json, value.Value);
}
