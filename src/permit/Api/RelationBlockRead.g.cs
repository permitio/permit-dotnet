// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ResourceRead"/>.</summary>
public sealed record RelationBlockRead
{
    /// <summary>The resource key.</summary>
    public string Resource { get; init; } = "";

    /// <summary>Unique id of the related resource.</summary>
    public string ResourceId { get; init; } = "";

    internal static RelationBlockRead ReadJson(JsonInput json)
    {
        var fields = json.Object("RelationBlockRead");
        return new()
        {
            Resource = fields.Required("resource", JsonInput.Text),
            ResourceId = fields.Required("resource_id", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RelationBlockRead")
            .Add("Resource", Resource)
            .Add("ResourceId", ResourceId)
            .ToString();
}
