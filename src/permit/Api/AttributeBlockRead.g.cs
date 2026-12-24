// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ResourceRead"/>.</summary>
public sealed record AttributeBlockRead
{
    /// <summary>
    /// Optional description string explaining what data this attribute will store.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Unique id of the attribute.</summary>
    public string Id { get; init; } = "";

    /// <summary>Attribute key.</summary>
    public string? Key { get; init; }

    /// <summary>
    /// The type of the attribute: <c>bool</c>, <c>number</c> (ints, floats), <c>time</c> (a
    /// timestamp), <c>string</c>, <c>json</c>, <c>array</c>, <c>object</c> or <c>object_array</c>.
    /// </summary>
    public AttributeType Type { get; init; }

    internal static AttributeBlockRead ReadJson(JsonInput json)
    {
        var fields = json.Object("AttributeBlockRead");
        return new()
        {
            Description = fields.Optional("description", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Optional("key", JsonInput.Text),
            Type = fields.Required("type", AttributeType.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AttributeBlockRead")
            .Add("Description", Description)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("Type", Type)
            .ToString();
}
