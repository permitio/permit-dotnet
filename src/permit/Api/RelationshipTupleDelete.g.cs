// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.RelationshipTuples.BulkDeleteAsync</c> or
/// <c>permit.RelationshipTuples.DeleteAsync</c>.
/// </summary>
public sealed record RelationshipTupleDelete
{
    /// <summary>
    /// The resource instance on which the new relation is assigned (accepts either the resource
    /// instance id or resource_key:resource_instance_key).
    /// </summary>
    public required string ObjectKey { get; init; }

    /// <summary>The key of the relation, not its ID.</summary>
    /// <remarks>The relation to assign between the subject and object.</remarks>
    public required string Relation { get; init; }

    /// <summary>
    /// The resource instance assigned the new relation (accepts either the resource instance id or
    /// resource_key:resource_instance_key).
    /// </summary>
    public required string Subject { get; init; }

    internal static void WriteJson(JsonOutput json, RelationshipTupleDelete value)
    {
        var fields = json.Object("RelationshipTupleDelete");
        fields.Required("object", value.ObjectKey, JsonOutput.Text);
        fields.Required("relation", value.Relation, JsonOutput.Text);
        fields.Required("subject", value.Subject, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RelationshipTupleDelete")
            .Add("ObjectKey", ObjectKey)
            .Add("Relation", Relation)
            .Add("Subject", Subject)
            .ToString();
}
