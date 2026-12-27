// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="WebhookRead"/>.</summary>
/// <remarks>
/// <para>The properties are the values that this version knows. The API can add values, and a new
/// one keeps its text.</para>
/// <para>Early access: the API may change, and this type with it, also in a minor release.</para>
/// </remarks>
public readonly record struct WebhookType
{
    private readonly string? value;

    /// <summary>Wraps a value, also one that this version does not know.</summary>
    /// <param name="value">The value as the API writes it.</param>
    public WebhookType(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.value = value;
    }

    /// <summary>The value <c>elements</c>.</summary>
    public static WebhookType Elements { get; } = new("elements");

    /// <summary>The value <c>pdp_sync_error</c>.</summary>
    public static WebhookType PdpSyncError { get; } = new("pdp_sync_error");

    /// <summary>The value as the API writes it.</summary>
    public string Value => value ?? "";

    /// <summary>Returns the value as the API writes it.</summary>
    public override string ToString() => Value;

    internal static WebhookType ReadJson(JsonInput json) => new(JsonInput.Text(json));

    internal static void WriteJson(JsonOutput json, WebhookType value) =>
        JsonOutput.Text(json, value.Value);
}
