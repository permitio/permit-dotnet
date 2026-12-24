using PermitSDK.Api;

namespace PermitSDK;

/// <summary>What <see cref="UsersService.SyncAsync"/> did.</summary>
public sealed record UserSyncResult
{
    /// <summary>The user after the change.</summary>
    public required UserRead User { get; init; }

    /// <summary>
    /// Whether the API created the user, and did not update one that existed already.
    /// </summary>
    /// <remarks>
    /// The client sends the request again after a lost reply, a server error or a conflict. If an
    /// earlier request created the user, this is false although the call created it. So do not rely
    /// on it for a step that must not be missed, such as a welcome message.
    /// </remarks>
    public required bool Created { get; init; }
}
