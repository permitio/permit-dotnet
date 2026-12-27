using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>A tenant, as the PDP knows it.</summary>
public sealed record TenantDetails
{
    /// <summary>The key of the tenant.</summary>
    public string Key { get; init; } = "";

    /// <summary>The attributes of the tenant. Without any it is empty.</summary>
    public IReadOnlyDictionary<string, JsonElement> Attributes { get; init; } = Values.NoElements;

    internal static TenantDetails ReadJson(JsonInput json)
    {
        var fields = json.Object("TenantDetails");
        return new()
        {
            Key = fields.Required("key", JsonInput.Text),
            Attributes = fields.Optional("attributes", JsonInput.AnyObject) ?? Values.NoElements,
        };
    }

    /// <summary>Returns the key for a log. The attributes show as [REDACTED].</summary>
    public override string ToString() =>
        new ModelText("TenantDetails").Add("Key", Key).Redact("Attributes", Attributes).ToString();
}
