// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="TaskResultEnvironmentRead"/> or
/// <see cref="TaskResultPolicyGuardScopeRead"/>.
/// </summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct TaskResultStatus
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public TaskResultStatus(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>processing</c>.</summary>
    public static TaskResultStatus Processing { get; } = new("processing");

    /// <summary>The value <c>success</c>.</summary>
    public static TaskResultStatus Success { get; } = new("success");

    /// <summary>The value <c>failure</c>.</summary>
    public static TaskResultStatus Failure { get; } = new("failure");

    /// <summary>The value <c>cancelled</c>.</summary>
    public static TaskResultStatus Cancelled { get; } = new("cancelled");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static TaskResultStatus ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, TaskResultStatus value) =>
        JsonOutput.Text(json, value.Value);
}
