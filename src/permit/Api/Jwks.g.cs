// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="JwksConfig"/>.</summary>
public sealed record Jwks
{
    /// <summary>
    /// The keys to match against the request headers: public keys only. A key carrying a private
    /// member (<c>d</c>, <c>p</c>, <c>q</c>, <c>dp</c>, <c>dq</c>, <c>qi</c>, <c>oth</c>,
    /// <c>k</c>), or a symmetric <c>oct</c> key, is refused on write, except that an update may
    /// send back a key exactly as stored. Reads show each key without those members and leave
    /// <c>oct</c> keys out.
    /// </summary>
    public required IReadOnlyList<IReadOnlyDictionary<string, object?>> Keys { get; init; }

    internal static Jwks ReadJson(JsonInput json)
    {
        var fields = json.Object("Jwks");
        return new()
        {
            Keys = fields.Required("keys", JsonInput.List(JsonInput.Values)),
        };
    }

    internal static void WriteJson(JsonOutput json, Jwks value)
    {
        var fields = json.Object("Jwks");
        fields.Required(
            "keys",
            value.Keys,
            JsonOutput.List<IReadOnlyDictionary<string, object?>>(JsonOutput.StoredObject)
        );
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("Jwks")
            .Redact("Keys", Keys)
            .ToString();
}
