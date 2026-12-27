using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The condition set rules of an environment. A rule gives the users of a user set a permission on
/// the resources of a resource set, see <see cref="ConditionSetsService"/>.
/// </summary>
/// <example>
/// <code>
/// var rule = new ConditionSetRuleCreate
/// {
///     UserSet = "employees",
///     Permission = "document:read",
///     ResourceSet = "public_documents",
/// };
/// await permit.ConditionSetRules.CreateAsync(rule);
///
/// var ofEmployees = new ConditionSetRuleListOptions { UserSet = "employees" };
/// await foreach (var found in permit.ConditionSetRules.ListAllAsync(ofEmployees))
/// {
///     Console.WriteLine($"{found.Permission} on {found.ResourceSet}");
/// }
/// </code>
/// </example>
public class ConditionSetRulesService
{
    private readonly Caller caller;

    internal ConditionSetRulesService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected ConditionSetRulesService()
        : this(Caller.OfTestDouble) { }

    /// <summary>Reads one page of the rules.</summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<ConditionSetRuleRead>> ListAsync(
        ConditionSetRuleListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.ConditionSetRules.List),
            options,
            ConditionSetRuleRead.ReadJson,
            cancellationToken
        );

    /// <summary>Returns all rules that match. Only a loop over them sends requests.</summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The rules.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<ConditionSetRuleRead> ListAllAsync(
        ConditionSetRuleListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.ConditionSetRules.List),
            options,
            ConditionSetRuleRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Creates a rule. Give the permission with its resource, such as <c>document:read</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A rule can also be for a role or for a whole resource. With <c>IsRole</c>, <c>UserSet</c> is
    /// the key of a tenant role, and with <c>IsResource</c>, <c>ResourceSet</c> is the key of a
    /// resource. Without them, the API also takes a key that no condition set has for a tenant role
    /// or a resource. The rule is then for all users with the role, or for the whole resource.
    /// </para>
    /// <para>
    /// After a <see cref="PermitServerException"/> or a <see cref="PermitConnectionException"/> the
    /// rule may exist. <see cref="ListAsync"/> tells.
    /// </para>
    /// </remarks>
    /// <param name="rule">The user set, the permission and the resource set.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The rules that the API created.</returns>
    /// <exception cref="PermitConflictException">There is already such a rule.</exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such action, no such user set or tenant role, or no such resource set or
    /// resource.
    /// </exception>
    /// <exception cref="PermitApiException">
    /// The status is 400 if the permission is for another resource than the resource set.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<ConditionSetRuleRead>> CreateAsync(
        ConditionSetRuleCreate rule,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ConditionSetRules.Create).WithBody(
                rule,
                ConditionSetRuleCreate.WriteJson
            ),
            JsonInput.List(ConditionSetRuleRead.ReadJson),
            cancellationToken
        );

    /// <summary>
    /// Deletes a rule, which is given as for <see cref="CreateAsync"/>. The user set and the
    /// resource set stay.
    /// </summary>
    /// <remarks>
    /// Here too, the API takes a key that no condition set has for a tenant role or a resource, and
    /// deletes the rule for all users with the role, or for the whole resource.
    /// </remarks>
    /// <param name="rule">The user set, the permission and the resource set.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="PermitNotFoundException">
    /// There is no such rule. If the reply to a first attempt was lost, that attempt can also have
    /// deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(
        ConditionSetRuleRemove rule,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.ConditionSetRules.Delete).WithBody(
                rule,
                ConditionSetRuleRemove.WriteJson
            ),
            cancellationToken
        );
}
