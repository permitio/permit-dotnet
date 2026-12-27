// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ResourceRead"/>.</summary>
public sealed record ActionBlockRead
{
    /// <summary>The attributes.</summary>
    public IReadOnlyDictionary<string, JsonElement>? Attributes { get; init; }

    /// <summary>
    /// Optional description string explaining what this action represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the action.</summary>
    public string Id { get; init; } = "";

    /// <summary>Action key.</summary>
    public string? Key { get; init; }

    /// <summary>A more descriptive name for the action.</summary>
    public string? Name { get; init; }

    internal static ActionBlockRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ActionBlockRead");
        return new()
        {
            Attributes = fields.Optional("attributes", JsonInput.AnyObject),
            Description = fields.Optional("description", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Optional("key", JsonInput.Text),
            Name = fields.Optional("name", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ActionBlockRead")
            .Redact("Attributes", Attributes)
            .Add("Description", Description)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Name", Name)
            .ToString();
}
