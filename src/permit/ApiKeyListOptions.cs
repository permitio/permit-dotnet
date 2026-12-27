using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// Which API keys <c>permit.ApiKeys</c> lists, and which page of them. A filter that is null keeps
/// all.
/// </summary>
public sealed record ApiKeyListOptions : ListOptions
{
    /// <summary>
    /// Lists only keys of this level, such as <see cref="ApiKeyObjectType.Env"/> for keys to one
    /// environment.
    /// </summary>
    public ApiKeyObjectType? ObjectType { get; init; }

    /// <summary>
    /// Lists only keys to this project or to an environment of it, given by the ID of the project.
    /// The API does not find a project by its key here.
    /// </summary>
    public string? ProjectId { get; init; }

    internal override void AddFilters(Query query) =>
        query.AddFilter("object_type", ObjectType?.Value).AddFilter("proj_id", ProjectId);
}
