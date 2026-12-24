// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ConditionSetRenderIssueRead"/>.</summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct RenderIssueCode
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public RenderIssueCode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>opa_check</c>.</summary>
    public static RenderIssueCode OpaCheck { get; } = new("opa_check");

    /// <summary>The value <c>unreadable</c>.</summary>
    public static RenderIssueCode Unreadable { get; } = new("unreadable");

    /// <summary>The value <c>portability</c>.</summary>
    public static RenderIssueCode Portability { get; } = new("portability");

    /// <summary>The value <c>too_large</c>.</summary>
    public static RenderIssueCode TooLarge { get; } = new("too_large");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static RenderIssueCode ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, RenderIssueCode value) =>
        JsonOutput.Text(json, value.Value);
}
