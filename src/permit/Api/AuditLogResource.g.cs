// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="AuditLogObjects"/>.</summary>
public sealed record AuditLogResource
{
    /// <summary>The attributes.</summary>
    public IReadOnlyList<AuditLogResourceAttribute>? Attributes { get; init; }

    /// <summary>The value of <c>created_at</c>.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>The ID.</summary>
    public string Id { get; init; } = "";

    /// <summary>The key.</summary>
    public string Key { get; init; } = "";

    /// <summary>The name.</summary>
    public string? Name { get; init; }

    /// <summary>The value of <c>updated_at</c>.</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static AuditLogResource ReadJson(JsonInput json)
    {
        var fields = json.Object("AuditLogResource");
        return new()
        {
            Attributes = fields.Optional(
                "attributes",
                JsonInput.List(AuditLogResourceAttribute.ReadJson)
            ),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Optional("name", JsonInput.Text),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AuditLogResource")
            .Add("Attributes", Attributes)
            .Add("CreatedAt", CreatedAt)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
