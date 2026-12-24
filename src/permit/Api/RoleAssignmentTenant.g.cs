// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="RoleAssignmentDetailedRead"/>.</summary>
public sealed record RoleAssignmentTenant
{
    /// <summary>The attributes.</summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>The ID.</summary>
    public string Id { get; init; } = "";

    /// <summary>The key.</summary>
    public string Key { get; init; } = "";

    /// <summary>The name.</summary>
    public string Name { get; init; } = "";

    internal static RoleAssignmentTenant ReadJson(JsonInput json)
    {
        var fields = json.Object("RoleAssignmentTenant");
        return new()
        {
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RoleAssignmentTenant")
            .Redact("Attributes", Attributes)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .ToString();
}
