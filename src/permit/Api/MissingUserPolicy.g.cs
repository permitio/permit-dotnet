// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.RoleAssignments.BulkAssignAsync</c>.</summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct MissingUserPolicy
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public MissingUserPolicy(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>fail</c>.</summary>
    public static MissingUserPolicy Fail { get; } = new("fail");

    /// <summary>The value <c>ignore</c>.</summary>
    public static MissingUserPolicy Ignore { get; } = new("ignore");

    /// <summary>The value <c>create</c>.</summary>
    public static MissingUserPolicy Create { get; } = new("create");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static MissingUserPolicy ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, MissingUserPolicy value) =>
        JsonOutput.Text(json, value.Value);
}
