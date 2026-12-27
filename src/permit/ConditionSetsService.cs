using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The condition sets of an environment. A user set holds the users, and a resource set the
/// resources, whose attributes match its conditions. A rule gives a user set a permission on a
/// resource set.
/// </summary>
/// <remarks>
/// <para>
/// Each object in the conditions has exactly one key: an attribute such as <c>user.plan</c>, or
/// <c>allOf</c>, <c>anyOf</c> or <c>not</c>. To combine conditions, put them in the list of
/// <c>allOf</c> or <c>anyOf</c>.
/// </para>
/// <para>
/// A set can have a parent of the same type, and for the same resource. It then holds only what
/// matches its own conditions and those of all sets above it.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var hasEmail = new Dictionary&lt;string, object?>
/// {
///     ["user.email"] = new Dictionary&lt;string, object?> { ["contains"] = "@example.com" },
/// };
/// var employees = await permit.ConditionSets.CreateAsync(
///     new ConditionSetCreate
///     {
///         Key = "employees",
///         Name = "Employees",
///         Type = ConditionSetType.Userset,
///         Conditions = new Dictionary&lt;string, object?> { ["allOf"] = new[] { hasEmail } },
///     }
/// );
///
/// var isPublic = new Dictionary&lt;string, object?>
/// {
///     ["resource.public"] = new Dictionary&lt;string, object?> { ["equals"] = true },
/// };
/// var publicDocuments = await permit.ConditionSets.CreateAsync(
///     new ConditionSetCreate
///     {
///         Key = "public_documents",
///         Name = "Public documents",
///         Type = ConditionSetType.Resourceset,
///         ResourceId = "document",
///         Conditions = new Dictionary&lt;string, object?> { ["allOf"] = new[] { isPublic } },
///     }
/// );
/// </code>
/// </example>
public class ConditionSetsService
{
    private readonly Caller caller;

    internal ConditionSetsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ConditionSetsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Reads one page of the condition sets. The API leaves out the sets that it makes itself for
    /// roles and resources. <see cref="GetAsync"/> can read them.
    /// </summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ConditionSetRead>> ListAsync(
        ConditionSetListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ConditionSets.List),
            options,
            ConditionSetRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all condition sets that match, without those that <see cref="ListAsync"/> leaves
    /// out. Only a loop over them sends requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The condition sets.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ConditionSetRead> ListAllAsync(
        ConditionSetListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ConditionSets.List),
            options,
            ConditionSetRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Creates a condition set. To put it under a parent, give the ID of the parent and not its
    /// key, which the API answers with an error.
    /// </summary>
    /// <remarks>
    /// The API also stores some conditions that it cannot apply, and this call does not report it.
    /// A later <see cref="GetAsync"/> can name the problem, in
    /// <see cref="ConditionSetRead.RenderIssue"/>.
    /// </remarks>
    /// <param name="conditionSet">The condition set to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The condition set as the API stored it.</returns>
    /// <exception cref="PermitConflictException">
    /// There is already a condition set with this key or name, or a role with this key, which can
    /// also be a role of a resource.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such resource or parent.</exception>
    /// <exception cref="PermitApiException">
    /// The call failed, for example with status 400 because the API does not accept the conditions,
    /// or 406 because the parent has another type or resource.
    /// <see cref="PermitApiException.Detail"/> says why.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ConditionSetRead> CreateAsync(
        ConditionSetCreate conditionSet,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ConditionSets.Create).WithBody(
                conditionSet,
                ConditionSetCreate.WriteJson
            ),
            ConditionSetRead.ReadJson,
            cancellationToken
        );

    /// <summary>Reads a condition set.</summary>
    /// <param name="conditionSet">The key or ID of the condition set.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The condition set.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such condition set.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ConditionSetRead> GetAsync(
        string conditionSet,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ConditionSets.Get, conditionSet),
            ConditionSetRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Changes a condition set. Properties that are null in the update stay as they are, and each
    /// one that it has replaces the whole old value. Give the ID of the parent to change it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The API also stores some conditions that it cannot apply, and this call does not report it.
    /// Checks then use the conditions from before this update until you correct them. A later
    /// <see cref="GetAsync"/> can name the problem, in <see cref="ConditionSetRead.RenderIssue"/>.
    /// </para>
    /// <para>
    /// So do not empty the conditions to take access away. The API cannot apply an empty map, nor
    /// an empty group in a user set without a parent, and the users keep their access. A set with a
    /// parent and an empty group matches all that the parent matches. To take access away, delete
    /// the rules of the set, or the set itself.
    /// </para>
    /// </remarks>
    /// <param name="conditionSet">The key or ID of the condition set.</param>
    /// <param name="update">The changes.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The condition set after the change.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// Another condition set already has this name.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such condition set or parent.
    /// </exception>
    /// <exception cref="PermitApiException">
    /// The call failed, for example with status 400 because the API does not accept the conditions,
    /// or 406 because the parent has another type or resource, or is the condition set itself or a
    /// set below it. <see cref="PermitApiException.Detail"/> says why.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<ConditionSetRead> UpdateAsync(
        string conditionSet,
        ConditionSetUpdate update,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ConditionSets.Update, conditionSet).WithBody(
                update,
                ConditionSetUpdate.WriteJson
            ),
            ConditionSetRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Deletes a condition set with its rules. The API also deletes all sets below it, which
    /// <see cref="GetDescendantsAsync"/> returns, with their rules, so users can lose access.
    /// </summary>
    /// <param name="conditionSet">The key or ID of the condition set.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such condition set, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        string conditionSet,
        CancellationToken cancellationToken = default
    ) => caller.SendAsync(new Call(Routes.ConditionSets.Delete, conditionSet), cancellationToken);

    /// <summary>
    /// Reads the parent of a condition set, the parent of the parent, and so on. The API gives all
    /// of them in one reply.
    /// </summary>
    /// <param name="conditionSet">The key or ID of the condition set.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The condition sets, from the parent up.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such condition set.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<ConditionSetRead>> GetAncestorsAsync(
        string conditionSet,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ConditionSets.GetAncestors, conditionSet),
            JsonInput.List(ConditionSetRead.ReadJson),
            cancellationToken
        );

    /// <summary>
    /// Reads the condition sets whose parent is a condition set, their own children, and so on. The
    /// API gives all of them in one reply.
    /// </summary>
    /// <param name="conditionSet">The key or ID of the condition set.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The condition sets, in the order of the API.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such condition set.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<ConditionSetRead>> GetDescendantsAsync(
        string conditionSet,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ConditionSets.GetDescendants, conditionSet),
            JsonInput.List(ConditionSetRead.ReadJson),
            cancellationToken
        );
}
