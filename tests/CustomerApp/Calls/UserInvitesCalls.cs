using PermitSDK;
using PermitSDK.Api;

internal static class UserInvitesCalls
{
    public static async Task MakeAsync(UserInvitesService userInvites, CancellationToken stop)
    {
        Dictionary<string, object?> attributes = new() { ["office"] = 3 };
        UserRead approved = await userInvites.ApproveAsync(
            "invite-1",
            new UserInviteApprove
            {
                Key = "ada",
                Email = "ada@example.com",
                Attributes = attributes,
            },
            stop
        );
        UserInviteRead created = await userInvites.CreateAsync(
            new UserInviteCreate
            {
                Key = "ada",
                Email = "ada@example.com",
                FirstName = "Ada",
                LastName = null,
                Status = UserInviteStatus.Pending,
                RoleId = "7c1e",
                TenantId = "9b0a",
                ResourceInstanceId = null,
            },
            stop
        );
        await userInvites.DeleteAsync("invite-1", stop);
        UserInviteRead read = await userInvites.GetAsync("invite-1", stop);
        IAsyncEnumerable<UserInviteRead> all = userInvites.ListAllAsync(
            new UserInviteListOptions(),
            stop
        );
        Page<UserInviteRead> page = await userInvites.ListAsync(new UserInviteListOptions(), stop);
        UserInviteRead updated = await userInvites.UpdateAsync(
            "invite-1",
            new UserInviteUpdate
            {
                Key = "ada",
                Email = "ada@example.com",
                FirstName = "Ada",
                LastName = null,
                Status = UserInviteStatus.Pending,
                RoleId = "7c1e",
                TenantId = "9b0a",
                ResourceInstanceId = null,
            },
            stop
        );
    }
}
