using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Which relationship tuples to list, and which page of them. A tuple has to match every filter
/// that is set.
/// </summary>
public sealed record RelationshipTupleListOptions : ListOptions
{
    /// <summary>Lists only the tuples in the tenant with this key or ID.</summary>
    public string? Tenant { get; init; }

    /// <summary>
    /// Lists only the tuples with this subject, such as <c>folder:finance</c>, or its ID.
    /// </summary>
    public string? Subject { get; init; }

    /// <summary>
    /// Lists only the tuples with this relation, by its key, such as <c>parent</c>, or its ID.
    /// Relations of several resources can have the same key.
    /// </summary>
    public string? Relation { get; init; }

    /// <summary>
    /// Lists only the tuples with this object, such as <c>document:report-7</c>, or its ID.
    /// </summary>
    public string? ObjectKey { get; init; }

    /// <summary>
    /// Lists only the tuples whose subject is an instance of the resource with this key or ID, such
    /// as <c>folder</c>.
    /// </summary>
    public string? SubjectType { get; init; }

    /// <summary>
    /// Lists only the tuples whose object is an instance of the resource with this key or ID, such
    /// as <c>document</c>.
    /// </summary>
    public string? ObjectType { get; init; }

    /// <summary>
    /// Whether to ask for <see cref="Page{T}.TotalCount"/>, which is null without this.
    /// <see cref="RelationshipTuplesService.ListDetailedAsync"/> always returns it. The API marks
    /// its parameter for this as deprecated.
    /// </summary>
    public bool IncludeTotalCount { get; init; }

    internal override void AddFilters(Query query) =>
        query
            .AddFilter("tenant", Tenant)
            .AddFilter("subject", Subject)
            .AddFilter("relation", Relation)
            .AddFilter("object", ObjectKey)
            .AddFilter("subject_type", SubjectType)
            .AddFilter("object_type", ObjectType)
            .Add("include_total_count", IncludeTotalCount ? "true" : null);
}
