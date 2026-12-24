// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ApiKeyCreate"/> or <see cref="ApiKeyRead"/>.</summary>
/// <remarks>
/// The properties are the values that this version knows. The API can add values, and a new one
/// keeps its text.
/// </remarks>
public readonly record struct ApiKeyOwnerType
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public ApiKeyOwnerType(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>pdp_config</c>.</summary>
    public static ApiKeyOwnerType PdpConfig { get; } = new("pdp_config");

    /// <summary>The value <c>member</c>.</summary>
    public static ApiKeyOwnerType Member { get; } = new("member");

    /// <summary>The value <c>elements</c>.</summary>
    public static ApiKeyOwnerType Elements { get; } = new("elements");

    /// <summary>The value <c>nats_pdp_config</c>.</summary>
    public static ApiKeyOwnerType NatsPdpConfig { get; } = new("nats_pdp_config");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static ApiKeyOwnerType ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, ApiKeyOwnerType value) =>
        JsonOutput.Text(json, value.Value);
}
