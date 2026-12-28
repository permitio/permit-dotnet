using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The attributes that users can have, with the type of each one. Conditions of a user set can use
/// them. For the attributes of a resource, see <see cref="ResourceAttributesService"/>.
/// </summary>
/// <example>
/// <code>
/// var level = new ResourceAttributeCreate { Key = "level", Type = AttributeType.Number };
/// await permit.UserAttributes.CreateAsync(level);
/// var anna = new UserUpdate
/// {
///     Attributes = new Dictionary&lt;string, object?> { ["level"] = 3 },
/// };
/// await permit.Users.UpdateAsync("anna", anna);
/// </code>
/// </example>
public class UserAttributesService
{
    private readonly Caller caller;

    internal UserAttributesService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected UserAttributesService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the attributes of users.</summary>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page. It has no total count.</returns>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ResourceAttributeRead>> ListAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.UserAttributes.List),
            options,
            ResourceAttributeRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all attributes of users. Only a loop over them sends requests.
    /// </summary>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The attributes.</returns>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ResourceAttributeRead> ListAllAsync(
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.UserAttributes.List),
            options,
            ResourceAttributeRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>Creates an attribute. The API refuses the key <c>type</c>.</summary>
    /// <param name="attribute">The attribute to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The attribute as the API stored it.</returns>
    /// <exception cref="PermitConflictException">
    /// Users already have an attribute with this key, or a published condition set uses the
    /// attribute and could not take its type.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceAttributeRead> CreateAsync(
        ResourceAttributeCreate attribute,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.UserAttributes.Create).WithBody(
                attribute,
                ResourceAttributeCreate.WriteJson
            ),
            ResourceAttributeRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads an attribute.</summary>
    /// <param name="attribute">The key or ID of the attribute.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The attribute.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such attribute.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceAttributeRead> GetAsync(
        string attribute,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.UserAttributes.Get, attribute),
            ResourceAttributeRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes an attribute. Properties that are null in the update stay as they are. The API
    /// refuses to change an attribute that is built in.
    /// </summary>
    /// <param name="attribute">The key or ID of the attribute.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The attribute after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// A published condition set uses the attribute and could not take its new type.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such attribute.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ResourceAttributeRead> UpdateAsync(
        string attribute,
        ResourceAttributeUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.UserAttributes.Update, attribute).WithBody(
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
    /// The API also deletes the user sets whose conditions use the attribute, with the sets below
    /// them and the rules of all these sets, so users can lose access. It keeps a set that uses the
    /// attribute only inside a <c>not</c>, and the resource sets of your resources.
    /// </remarks>
    /// <param name="attribute">The key or ID of the attribute.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such attribute, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string attribute,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.UserAttributes.Delete, attribute), cancellationToken);
}
