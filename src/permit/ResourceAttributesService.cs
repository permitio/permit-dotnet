using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The attributes that instances of a resource can have, with the type of each one. Conditions of a
/// resource set can use them.
/// </summary>
/// <example>
/// <code>
/// var isPublic = new ResourceAttributeCreate { Key = "public", Type = AttributeType.Bool };
/// await permit.ResourceAttributes.CreateAsync("document", isPublic);
/// await foreach (var attribute in permit.ResourceAttributes.ListAllAsync("document"))
/// {
///     Console.WriteLine($"{attribute.Key} is a {attribute.Type.Value}");
/// }
/// </code>
/// </example>
public class ResourceAttributesService
{
    private readonly Caller caller;

    internal ResourceAttributesService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ResourceAttributesService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the attributes of a resource.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page, which is empty if there is no such resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ResourceAttributeRead>> ListAsync(
        string resource,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ResourceAttributes.List, resource),
            options,
            ResourceAttributeRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all attributes of a resource. Only a loop over them sends requests.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The attributes, or none if there is no such resource.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ResourceAttributeRead> ListAllAsync(
        string resource,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ResourceAttributes.List, resource),
            options,
            ResourceAttributeRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates an attribute. The API refuses the key <c>type</c>.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="attribute">The attribute to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The attribute as the API stored it.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The resource already has an attribute with this key, or a published condition set uses the
    /// attribute and could not take its type.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceAttributeRead> CreateAsync(
        string resource,
        ResourceAttributeCreate attribute,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceAttributes.Create, resource).WithBody(
                attribute,
                ResourceAttributeCreate.WriteJson
            ),
            ResourceAttributeRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads an attribute.</summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="attribute">The key or ID of the attribute.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The attribute.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or attribute.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceAttributeRead> GetAsync(
        string resource,
        string attribute,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceAttributes.Get, resource, attribute),
            ResourceAttributeRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes an attribute. Properties that are null in the update stay as they are. The API
    /// refuses to change an attribute that is built in.
    /// </summary>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="attribute">The key or ID of the attribute.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The attribute after the change.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// A published condition set uses the attribute and could not take its new type.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or attribute.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceAttributeRead> UpdateAsync(
        string resource,
        string attribute,
        ResourceAttributeUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceAttributes.Update, resource, attribute).WithBody(
                update,
                ResourceAttributeUpdate.WriteJson
            ),
            ResourceAttributeRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes an attribute. The API refuses to delete one that is built in.
    /// </summary>
    /// <remarks>
    /// The API also deletes the resource sets of this resource whose conditions use the attribute,
    /// with the sets below them and the rules of all these sets, so users can lose access. It keeps
    /// a set that uses the attribute only inside a <c>not</c>, and the sets of other resources. For
    /// the built-in resource <c>__user</c>, which has the attributes of users, it deletes user sets
    /// in the same way.
    /// </remarks>
    /// <param name="resource">The key or ID of the resource.</param>
    /// <param name="attribute">The key or ID of the attribute.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such resource or attribute, unless an earlier attempt of this call may have
    /// deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string resource,
        string attribute,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ResourceAttributes.Delete, resource, attribute),
            cancellationToken
        );
}
