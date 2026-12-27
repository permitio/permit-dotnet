// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="MappingRule"/> or <see cref="MappingRuleUpdate"/>.</summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct MappingRuleHttpMethod
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public MappingRuleHttpMethod(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>get</c>.</summary>
    public static MappingRuleHttpMethod Get { get; } = new("get");

    /// <summary>The value <c>post</c>.</summary>
    public static MappingRuleHttpMethod Post { get; } = new("post");

    /// <summary>The value <c>put</c>.</summary>
    public static MappingRuleHttpMethod Put { get; } = new("put");

    /// <summary>The value <c>patch</c>.</summary>
    public static MappingRuleHttpMethod Patch { get; } = new("patch");

    /// <summary>The value <c>delete</c>.</summary>
    public static MappingRuleHttpMethod Delete { get; } = new("delete");

    /// <summary>The value <c>head</c>.</summary>
    public static MappingRuleHttpMethod Head { get; } = new("head");

    /// <summary>The value <c>options</c>.</summary>
    public static MappingRuleHttpMethod Options { get; } = new("options");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static MappingRuleHttpMethod ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, MappingRuleHttpMethod value) =>
        JsonOutput.Text(json, value.Value);
}
