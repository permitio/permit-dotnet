// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Sent by <c>permit.RelationshipTuples.BulkCreateAsync</c> or
/// <c>permit.RelationshipTuples.CreateAsync</c>.
/// </summary>
public sealed record RelationshipTupleCreate
{
    /// <summary>
    /// The resource instance on which the new relation is assigned (accepts either the resource
    /// instance id or resource_key:resource_instance_key).
    /// </summary>
    public required string ObjectKey { get; init; }

    /// <summary>The relation to assign between the subject and object.</summary>
    public required string Relation { get; init; }

    /// <summary>
    /// The resource instance assigned the new relation (accepts either the resource instance id or
    /// resource_key:resource_instance_key).
    /// </summary>
    public required string Subject { get; init; }

    /// <summary>
    /// The tenant of the subject and the object, which must be in the same tenant. It is required
    /// if neither exists, and both are then created in it. If both exist, it is not used. If only
    /// one exists, the other is created in the tenant of that one, so give the tenant of that one,
    /// or none. The API creates only an instance that you name by its type and its key, such as
    /// <c>document:budget</c>, and not one that you name by its ID. Takes a key or an ID, but
    /// <c>BulkCreateAsync</c> takes only a key if neither exists. The tuple that <c>CreateAsync</c>
    /// returns names the tenant that both are in.
    /// </summary>
    public string? Tenant { get; init; }

    internal static void WriteJson(JsonOutput json, RelationshipTupleCreate value)
    {
        var fields = json.Object("RelationshipTupleCreate");
        fields.Required("object", value.ObjectKey, JsonOutput.Text);
        fields.Required("relation", value.Relation, JsonOutput.Text);
        fields.Required("subject", value.Subject, JsonOutput.Text);
        fields.Optional("tenant", value.Tenant, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RelationshipTupleCreate")
            .Add("ObjectKey", ObjectKey)
            .Add("Relation", Relation)
            .Add("Subject", Subject)
            .Add("Tenant", Tenant)
            .ToString();
}
