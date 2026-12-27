// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="AuditLogObjects"/>.</summary>
public sealed record AuditLogUser
{
    /// <summary>The assigned roles.</summary>
    public IReadOnlyList<string>? AssignedRoles { get; init; }

    /// <summary>The attributes.</summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>The value of <c>created_at</c>.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>The email.</summary>
    public string? Email { get; init; }

    /// <summary>The first name.</summary>
    public string? FirstName { get; init; }

    /// <summary>The ID.</summary>
    public string Id { get; init; } = "";

    /// <summary>The key.</summary>
    public string Key { get; init; } = "";

    /// <summary>The last name.</summary>
    public string? LastName { get; init; }

    /// <summary>The value of <c>updated_at</c>.</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static AuditLogUser ReadJson(JsonInput json)
    {
        var fields = json.Object("AuditLogUser");
        return new()
        {
            AssignedRoles = fields.Optional("assigned_roles", JsonInput.List(JsonInput.Text)),
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Email = fields.Optional("email", JsonInput.Text),
            FirstName = fields.Optional("first_name", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            LastName = fields.Optional("last_name", JsonInput.Text),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AuditLogUser")
            .Add("AssignedRoles", AssignedRoles)
            .Redact("Attributes", Attributes)
            .Add("CreatedAt", CreatedAt)
            .Redact("Email", Email)
            .Redact("FirstName", FirstName)
            .Add("Id", Id)
            .Add("Key", Key)
            .Redact("LastName", LastName)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
