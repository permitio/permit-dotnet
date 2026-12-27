// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="ResourceInstanceDetailedRead"/>.</summary>
public sealed record RelationshipTupleSummary
{
    /// <summary>Resource_key:resource_instance_key of the object.</summary>
    public string ObjectKey { get; init; } = "";

    /// <summary>Key of the assigned relation.</summary>
    public string Relation { get; init; } = "";

    /// <summary>Resource_key:resource_instance_key of the subject.</summary>
    public string Subject { get; init; } = "";

    internal static RelationshipTupleSummary ReadJson(JsonInput json)
    {
        var fields = json.Object("RelationshipTupleSummary");
        return new()
        {
            ObjectKey = fields.Required("object", JsonInput.Text),
            Relation = fields.Required("relation", JsonInput.Text),
            Subject = fields.Required("subject", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RelationshipTupleSummary")
            .Add("ObjectKey", ObjectKey)
            .Add("Relation", Relation)
            .Add("Subject", Subject)
            .ToString();
}
