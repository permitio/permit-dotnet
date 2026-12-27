using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>An object, as the PDP knows it.</summary>
public sealed record ResourceDetails
{
    /// <summary>The key of the resource type.</summary>
    public string Type { get; init; } = "";

    /// <summary>The key of the object.</summary>
    public string Key { get; init; } = "";

    /// <summary>
    /// The attributes of the object. The cloud PDP does not return them, so there it is always
    /// empty. In a reply of the PDP container, empty means that the object has none.
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement> Attributes { get; init; } = Values.NoElements;

    internal static ResourceDetails ReadJson(JsonInput json)
    {
        var fields = json.Object("ResourceDetails");
        return new()
        {
            Type = fields.Required("type", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Attributes = fields.Optional("attributes", JsonInput.AnyObject) ?? Values.NoElements,
        };
    }

    /// <summary>
    /// Returns the type and the key for a log. The attributes show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceDetails")
            .Add("Type", Type)
            .Add("Key", Key)
            .Redact("Attributes", Attributes)
            .ToString();
}
