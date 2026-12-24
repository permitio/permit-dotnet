using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The groups of an environment. The members of a group are users, and they get the roles that the
/// group has on objects. A group can join another one, and its members then get the roles of that
/// group too, see <see cref="JoinGroupAsync"/>.
/// </summary>
/// <remarks>
/// <para>
/// A group is an object of a resource type, which is <c>group</c> unless <see cref="CreateAsync"/>
/// names another. The methods take a group as <c>support</c> if its type is <c>group</c>, as
/// <c>team:support</c> for another type, or by its ID. Put the type in front, such as
/// <c>group:direct</c>, also if the key is <c>direct</c> or has the form of a UUID.
/// </para>
/// <para>
/// The lists of the users, roles, children and parents of a group take its key and not its ID. For
/// an ID they are empty.
/// </para>
/// <para>
/// A group belongs to one tenant, and its users and roles are always assigned in that tenant. So
/// <see cref="GroupAssignUser.Tenant"/> and <see cref="GroupAddRole.Tenant"/> name the tenant of
/// the group, and not one of the user or the object. The API requires them, but it does not use
/// them.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var support = new GroupCreate { GroupInstanceKey = "support", GroupTenant = "acme" };
/// await permit.Groups.CreateAsync(support);
/// await permit.Groups.AssignRoleToGroupAsync(
///     "support",
///     new GroupAddRole
///     {
///         Role = "reviewer",
///         Resource = "document",
///         ResourceInstance = "report-7",
///         Tenant = "acme",
///     }
/// );
///
/// // Now anna is a reviewer of the document too.
/// var inAcme = new GroupAssignUser { Tenant = "acme" };
/// await permit.Groups.AssignUserToGroupAsync("anna", "support", inAcme);
/// </code>
/// </example>
public class GroupsService
{
    private readonly Caller caller;

    internal GroupsService(Caller caller) => this.caller = caller;

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected GroupsService()
        : this(Caller.OfTestDouble) { }

    /// <summary>
    /// Reads one page of the groups. The API lists every object whose resource type has a role
    /// <c>member</c>, also one that was not created as a group.
    /// </summary>
    /// <param name="options">The filters, and which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<GroupRead>> ListAsync(
        GroupListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Groups.List),
            options,
            GroupRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all groups that match, as in <see cref="ListAsync"/>. Only a loop over them sends
    /// requests.
    /// </summary>
    /// <param name="options">The filters, the page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The groups.</returns>
    /// <exception cref="ArgumentException">A filter is blank.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<GroupRead> ListAllAsync(
        GroupListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Groups.List),
            options,
            GroupRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Creates a group. If the environment does not have its resource type yet, the API creates it.
    /// If the type has no role <c>member</c>, the API also creates that role, without permissions.
    /// </summary>
    /// <param name="group">The group to create.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The new group.</returns>
    /// <exception cref="PermitNotFoundException">There is no such tenant.</exception>
    /// <exception cref="PermitConflictException">The group exists.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<GroupWithMembers> CreateAsync(
        GroupCreate group,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Groups.Create).WithBody(group, GroupCreate.WriteJson),
            GroupWithMembers.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Reads a group, without its users and roles. <see cref="ListAllUsersAsync"/> and
    /// <see cref="ListAllRolesAsync"/> return those.
    /// </summary>
    /// <remarks>
    /// The API returns the object that the key or ID names, also one that is not a group. So a
    /// reply does not prove that there is a group with this key.
    /// </remarks>
    /// <param name="group">The key or ID of the group.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The group.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such group.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<GroupRead> GetAsync(
        string group,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(new Call(Routes.Groups.Get, group), GroupRead.ReadJson, cancellationToken);

    /// <summary>
    /// Deletes a group, with the user invites for it. Its members lose the roles that they had
    /// through it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The API deletes the object that the key or ID names, also one that is not a group. Check a
    /// key that comes from outside your application before you call this method.
    /// </para>
    /// <para>
    /// If this was the last object of its resource type, the API also deletes the role
    /// <c>member</c> of the type, with the permissions that you gave it. <see cref="CreateAsync"/>
    /// makes the role again, but without permissions.
    /// </para>
    /// </remarks>
    /// <param name="group">The key or ID of the group.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such group, unless an earlier attempt of this call may have deleted it.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task DeleteAsync(string group, CancellationToken cancellationToken = default) =>
        caller.SendAsync(new Call(Routes.Groups.Delete, group), cancellationToken);

    /// <summary>
    /// Makes a user a member of a group, in the tenant of the group. The user does not have to
    /// belong to that tenant before.
    /// </summary>
    /// <param name="user">The key or ID of the user.</param>
    /// <param name="group">The key or ID of the group.</param>
    /// <param name="assignment">The tenant of the group, which is not one of the user.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The group.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such group or user.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<GroupWithMembers> AssignUserToGroupAsync(
        string user,
        string group,
        GroupAssignUser assignment,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Groups.AssignUserToGroup, group, user).WithBody(
                assignment,
                GroupAssignUser.WriteJson
            ),
            GroupWithMembers.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Removes a user from a group. Removing one who is not a member also succeeds. If the user has
    /// no other group or role in the tenant of the group, also none on its resource instances, the
    /// user no longer belongs to that tenant.
    /// </summary>
    /// <param name="user">The key or ID of the user.</param>
    /// <param name="group">The key or ID of the group.</param>
    /// <param name="assignment">The tenant of the group, which is not one of the user.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such group or user.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task RemoveUserFromGroupAsync(
        string user,
        string group,
        GroupAssignUser assignment,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Groups.RemoveUserFromGroup, group, user).WithBody(
                assignment,
                GroupAssignUser.WriteJson
            ),
            cancellationToken
        );

    /// <summary>Reads one page of the users who are members of a group.</summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="group">The key of the group, not its ID.</param>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page. It has no users if there is no such group.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<GroupUserRead>> ListUsersAsync(
        string group,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Groups.ListUsers, group),
            options,
            GroupUserRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all users who are members of a group. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="group">The key of the group, not its ID.</param>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The users. There are none if there is no such group.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<GroupUserRead> ListAllUsersAsync(
        string group,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Groups.ListUsers, group),
            options,
            GroupUserRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Gives a group a role on an object, so that its members get the role. If the object does not
    /// exist, the API creates it in the tenant of the group. Name the object by its key: the API
    /// takes an ID for the key of a new object.
    /// </summary>
    /// <param name="group">The key or ID of the group.</param>
    /// <param name="role">
    /// The role, the object, and the tenant of the group, which is not one of the object.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The group.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such group, role or resource type.
    /// </exception>
    /// <exception cref="PermitConflictException">
    /// The object is in another tenant than the group.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<GroupWithMembers> AssignRoleToGroupAsync(
        string group,
        GroupAddRole role,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Groups.AssignRoleToGroup, group).WithBody(role, GroupAddRole.WriteJson),
            GroupWithMembers.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Takes a role on an object from a group. If the group does not have the role, the call either
    /// succeeds or throws <see cref="PermitNotFoundException"/>, depending on the roles of other
    /// groups.
    /// </summary>
    /// <param name="group">The key or ID of the group.</param>
    /// <param name="role">
    /// The role, the object, and the tenant of the group, which is not one of the object.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// There is no such group, role or object, or the group does not have the role.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task RemoveRoleFromGroupAsync(
        string group,
        GroupAddRole role,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Groups.RemoveRoleFromGroup, group).WithBody(
                role,
                GroupAddRole.WriteJson
            ),
            cancellationToken
        );

    /// <summary>
    /// Reads one page of the roles that a group has on objects. The API leaves out a role with the
    /// key <c>member</c>, although the group has it.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="group">The key of the group, not its ID.</param>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such group.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<GroupRoleRead>> ListRolesAsync(
        string group,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Groups.ListRoles, group),
            options,
            GroupRoleRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns the roles that a group has on objects, except those with the key <c>member</c>, as
    /// in <see cref="ListRolesAsync"/>. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release.
    /// </remarks>
    /// <param name="group">The key of the group, not its ID.</param>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The roles.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such group.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<GroupRoleRead> ListAllRolesAsync(
        string group,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Groups.ListRoles, group),
            options,
            GroupRoleRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Lets a group join another group of the same resource type. The members of the group that
    /// joins get the roles of the other one, and not the reverse.
    /// </summary>
    /// <remarks>
    /// <para>
    /// For example, if <c>backend</c> joins <c>engineering</c>, the members of <c>backend</c> get
    /// the roles of <c>engineering</c>. The members of <c>engineering</c> get nothing from
    /// <c>backend</c>. The API calls <c>engineering</c> a child of <c>backend</c>, see
    /// <see cref="ListChildrenAsync"/>.
    /// </para>
    /// <para>
    /// If the reply is lost, the client does not send the request again, because the API refuses a
    /// group that has joined already.
    /// </para>
    /// </remarks>
    /// <param name="member">
    /// The key or ID of the group that joins, such as <c>backend</c>.
    /// </param>
    /// <param name="group">
    /// The group that it joins, such as <c>engineering</c>, by its ID or by its key without the
    /// resource type.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The group that joins.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">One of the groups does not exist.</exception>
    /// <exception cref="PermitConflictException">
    /// The group has joined the other one already.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<GroupWithMembers> JoinGroupAsync(
        string member,
        GroupAssignment group,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Groups.JoinGroup, member).WithBody(group, GroupAssignment.WriteJson),
            GroupWithMembers.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Lets a group leave a group that it joined with <see cref="JoinGroupAsync"/>. Its members
    /// lose the roles that they had through that group. Leaving a group that it has not joined also
    /// succeeds.
    /// </summary>
    /// <param name="member">The key or ID of the group that leaves.</param>
    /// <param name="group">
    /// The group that it leaves, by its ID or by its key without the resource type.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">
    /// One of the groups does not exist, or no group of this resource type has ever joined another.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task LeaveGroupAsync(
        string member,
        GroupAssignment group,
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.Groups.LeaveGroup, member).WithBody(group, GroupAssignment.WriteJson),
            cancellationToken
        );

    /// <summary>
    /// Reads one page of the children of a group: the groups that it has joined. The members of the
    /// group get the roles of its children.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release. To use a
    /// group of this list in another call, name it by its type and its key, such as
    /// <c>team:support</c>. Its <see cref="GroupRead.Id"/> is not the ID of the group here.
    /// </remarks>
    /// <param name="group">The key of the group, not its ID.</param>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such group.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<GroupRead>> ListChildrenAsync(
        string group,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Groups.ListChildren, group),
            options,
            GroupRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all children of a group: the groups that it has joined, as in
    /// <see cref="ListChildrenAsync"/>. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release. To use a
    /// group of this list in another call, name it by its type and its key, such as
    /// <c>team:support</c>. Its <see cref="GroupRead.Id"/> is not the ID of the group here.
    /// </remarks>
    /// <param name="group">The key of the group, not its ID.</param>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The groups.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such group.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<GroupRead> ListAllChildrenAsync(
        string group,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Groups.ListChildren, group),
            options,
            GroupRead.ReadJson,
            cancellationToken: cancellationToken
        );

    /// <summary>
    /// Reads one page of the parents of a group: the groups that have joined it. The members of the
    /// parents get the roles of the group.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release. To use a
    /// group of this list in another call, name it by its type and its key, such as
    /// <c>team:support</c>. Its <see cref="GroupRead.Id"/> is not the ID of the group here.
    /// </remarks>
    /// <param name="group">The key of the group, not its ID.</param>
    /// <param name="options">Which page to read.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such group.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<Page<GroupRead>> ListParentsAsync(
        string group,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAsync(
            new Call(Routes.Groups.ListParents, group),
            options,
            GroupRead.ReadJson,
            cancellationToken
        );

    /// <summary>
    /// Returns all parents of a group: the groups that have joined it, as in
    /// <see cref="ListParentsAsync"/>. Only a loop over them sends requests.
    /// </summary>
    /// <remarks>
    /// Early access: the API may change, and this method with it, also in a minor release. To use a
    /// group of this list in another call, name it by its type and its key, such as
    /// <c>team:support</c>. Its <see cref="GroupRead.Id"/> is not the ID of the group here.
    /// </remarks>
    /// <param name="group">The key of the group, not its ID.</param>
    /// <param name="options">The page to start at and the size of a page.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    /// <returns>The groups.</returns>
    /// <exception cref="ArgumentException">
    /// The key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    /// <exception cref="PermitNotFoundException">There is no such group.</exception>
    /// <exception cref="PermitException">A call failed.</exception>
    public virtual IAsyncEnumerable<GroupRead> ListAllParentsAsync(
        string group,
        ListOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        caller.ListAllAsync(
            new Call(Routes.Groups.ListParents, group),
            options,
            GroupRead.ReadJson,
            cancellationToken: cancellationToken
        );
}
