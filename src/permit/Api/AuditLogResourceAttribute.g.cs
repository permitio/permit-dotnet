// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="AuditLogResource"/>.</summary>
public sealed record AuditLogResourceAttribute
{
    /// <summary>The key.</summary>
    public string Key { get; init; } = "";

    /// <summary>The type.</summary>
    public AttributeType Type { get; init; }

    internal static AuditLogResourceAttribute ReadJson(JsonInput json)
    {
        var fields = json.Object("AuditLogResourceAttribute");
        return new()
        {
            Key = fields.Required("key", JsonInput.Text),
            Type = fields.Required("type", AttributeType.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AuditLogResourceAttribute")
            .Add("Key", Key)
            .Add("Type", Type)
            .ToString();
}
