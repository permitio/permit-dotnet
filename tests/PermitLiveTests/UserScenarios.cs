using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>Users, their attributes and their invites.</summary>
public class UserScenarios(LiveEnvironment live)
{
    private static readonly Dictionary<string, object?> InTheTeam = new() { ["team"] = "sdk" };

    [Fact]
    public async Task Users()
    {
        const string Key = "usr-ada";
        await live.CreateTenantAsync("usr-tenant");
        await live.CreateRoleAsync("usr-reader");
        await live.CreateRoleAsync("usr-writer");
        var users = live.Permit.Users;
        var created = await users.CreateAsync(
            new UserCreate
            {
                Key = Key,
                Email = "usr-ada@example.com",
                FirstName = "Ada",
                Attributes = InTheTeam,
                RoleAssignments =
                [
                    new UserRoleCreate { Role = "usr-reader", Tenant = "usr-tenant" },
                ],
            }
        );
        Assert.Equal(live.Id, created.EnvironmentId);
        var read = await users.GetAsync(Key);
        Assert.Equal((created.Id, "sdk"), (read.Id, read.Attributes?["team"].GetString()));
        Assert.Equal(Key, (await users.GetAsync(created.Id)).Key);
        var search = new UserListOptions { Search = "usr-ada@example.com", Role = "usr-reader" };
        await WaitForAsync(
            "The user in the list",
            async () => [.. (await users.ListAsync(search)).Items.Select(user => user.Key)],
            Key
        );

        var update = new UserUpdate { ClearFirstName = true, LastName = "Lovelace" };
        var updated = await users.UpdateAsync(Key, update);
        Assert.Null(updated.FirstName);
        Assert.Equal(("Lovelace", "usr-ada@example.com"), (updated.LastName, updated.Email));

        var writer = new UserRoleCreate { Role = "usr-writer", Tenant = "usr-tenant" };
        Assert.Equal("usr-tenant", (await users.AssignRoleAsync(Key, writer)).Tenant);
        await WaitForAsync("Both roles", () => live.RolesAsync(Key), "usr-reader", "usr-writer");
        Assert.Equal(2, (await live.RolesAsync(Key, "usr-tenant")).Count);
        await users.UnassignRoleAsync(
            Key,
            new UserRoleRemove { Role = "usr-writer", Tenant = "usr-tenant" }
        );
        await WaitForAsync("The end of a role", () => live.RolesAsync(Key), "usr-reader");
        await users.DeleteAsync(Key);
        await WaitUntilGoneAsync("the user", () => users.GetAsync(created.Id));
    }

    [Fact]
    public async Task A_sync_creates_or_updates_a_user()
    {
        const string Key = "synced-grace";
        var users = live.Permit.Users;
        var first = await users.SyncAsync(
            new UserCreate
            {
                Key = Key,
                FirstName = "Grace",
                Attributes = InTheTeam,
            }
        );
        Assert.True(first.Created);
        var second = await users.SyncAsync(
            new UserCreate { Key = Key, Email = "grace@example.com" }
        );
        Assert.False(second.Created);
        Assert.Equal(first.User.Id, second.User.Id);
        // A sync keeps what it leaves out.
        var read = await users.GetAsync(Key);
        Assert.Equal(("Grace", "grace@example.com"), (read.FirstName, read.Email));
        Assert.Equal("sdk", read.Attributes?["team"].GetString());
    }

    [Fact]
    public async Task Several_users_at_once()
    {
        var users = live.Permit.Users;
        await users.BulkCreateAsync([Named("bulk-user-1", "Ann"), Named("bulk-user-2", "Bob")]);
        await WaitForNamesAsync("Ann", "Bob");
        await users.BulkReplaceAsync([Named("bulk-user-1", "Ada"), Named("bulk-user-2", "Eve")]);
        await WaitForNamesAsync("Ada", "Eve");
        await users.BulkDeleteAsync(["bulk-user-1", "bulk-user-2"]);
        await WaitForNamesAsync();

        Task WaitForNamesAsync(params string[] names) =>
            WaitForAsync(
                "The change of the users",
                async () =>
                    await users
                        .ListAllAsync(new UserListOptions { Search = "bulk-user", PerPage = 1 })
                        .Select(user => user.FirstName ?? "")
                        .ToListAsync(),
                names
            );

        static UserCreate Named(string key, string name) => new() { Key = key, FirstName = name };
    }

    [Fact]
    public async Task User_attributes()
    {
        const string Key = "usr_level";
        var attributes = live.Permit.UserAttributes;
        var level = new ResourceAttributeCreate { Key = Key, Type = AttributeType.Number };
        var created = await attributes.CreateAsync(level);
        Assert.Equal(AttributeType.Number, created.Type);
        Assert.Equal(created.Id, (await attributes.GetAsync(Key)).Id);
        var paged = new ListOptions { PerPage = 1 };
        Assert.Single((await attributes.ListAsync(paged)).Items);
        var all = await attributes.ListAllAsync(paged).ToListAsync();
        Assert.Contains(all, attribute => attribute.Id == created.Id);
        var update = new ResourceAttributeUpdate { Description = "From 1 to 9" };
        Assert.Equal("From 1 to 9", (await attributes.UpdateAsync(Key, update)).Description);
        await attributes.DeleteAsync(Key);
        await WaitUntilGoneAsync("the attribute", () => attributes.GetAsync(created.Id));
    }

    [Fact]
    public async Task User_invites()
    {
        const string Email = "inv-alice@example.com";
        var tenant = await live.CreateTenantAsync("inv-tenant");
        var role = await live.CreateRoleAsync("inv-member");
        var invites = live.Permit.UserInvites;
        var alice = new UserInviteCreate
        {
            Email = Email,
            Key = Email,
            FirstName = "Alice",
            LastName = null,
            RoleId = role.Id,
            TenantId = tenant.Id,
            ResourceInstanceId = null,
            Status = UserInviteStatus.Pending,
        };
        var created = await invites.CreateAsync(alice);
        Assert.Equal((UserInviteStatus.Pending, role.Id), (created.Status, created.RoleId));
        Assert.Null(created.LastName);
        Assert.Equal(Email, (await invites.GetAsync(created.Id)).Key);
        var bob = alice with { Email = "inv-bob@example.com", Key = null, FirstName = null };
        var other = await invites.CreateAsync(bob);
        Assert.Null(other.Key);

        var paged = new UserInviteListOptions { PerPage = 1 };
        Assert.Single((await invites.ListAsync(paged)).Items);
        var all = await invites.ListAllAsync(paged).Select(invite => invite.Id).ToListAsync();
        Assert.Contains(created.Id, all);
        Assert.Contains(other.Id, all);

        var update = new UserInviteUpdate
        {
            Email = Email,
            Key = Email,
            FirstName = null,
            LastName = "Liddell",
            RoleId = role.Id,
            TenantId = tenant.Id,
            ResourceInstanceId = null,
            Status = UserInviteStatus.Pending,
        };
        Assert.Equal("Liddell", (await invites.UpdateAsync(created.Id, update)).LastName);
        var approval = new UserInviteApprove
        {
            Email = Email,
            Key = Email,
            Attributes = InTheTeam,
        };
        var user = await invites.ApproveAsync(created.Id, approval);
        Assert.Equal((Email, "sdk"), (user.Key, user.Attributes?["team"].GetString()));
        await invites.DeleteAsync(other.Id);
        await WaitUntilGoneAsync("the invite", () => invites.GetAsync(other.Id));
    }
}
