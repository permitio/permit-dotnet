// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ResourceRelations.CreateAsync</c>.</summary>
public sealed record RelationCreate
{
    /// <summary>
    /// An optional longer description of what this relation represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// A URL-friendly name of the relation (i.e: slug). You will be able to query later using this
    /// key instead of the id (UUID) of the relation.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>The name of the relation.</summary>
    public required string Name { get; init; }

    /// <summary>The subject resource ID or key.</summary>
    public required string SubjectResource { get; init; }

    internal static void WriteJson(JsonOutput json, RelationCreate value)
    {
        var fields = json.Object("RelationCreate");
        fields.Optional("description", value.Description, JsonOutput.Text);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("name", value.Name, JsonOutput.Text);
        fields.Required("subject_resource", value.SubjectResource, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RelationCreate")
            .Add("Description", Description)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("SubjectResource", SubjectResource)
            .ToString();
}
