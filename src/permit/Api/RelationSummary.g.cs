// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="RelationshipTupleDetailedRead"/>.</summary>
public sealed record RelationSummary
{
    /// <summary>
    /// An optional longer description of what this relation represents in your system.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// A URL-friendly name of the relation (i.e: slug). You will be able to query later using this
    /// key instead of the id (UUID) of the relation.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>The name of the relation.</summary>
    public string Name { get; init; } = "";

    internal static RelationSummary ReadJson(JsonInput json)
    {
        var fields = json.Object("RelationSummary");
        return new()
        {
            Description = fields.Optional("description", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            Name = fields.Required("name", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RelationSummary")
            .Add("Description", Description)
            .Add("Key", Key)
            .Add("Name", Name)
            .ToString();
}
