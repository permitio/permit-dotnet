using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>The users who may do an action on a resource.</summary>
public sealed record AuthorizedUsers
{
    /// <summary>
    /// What the PDP decided about: an object such as <c>document:report-7</c>, or a resource type
    /// such as <c>document:*</c>.
    /// </summary>
    public string Resource { get; init; } = "";

    /// <summary>The key of the tenant that the PDP decided about.</summary>
    public string Tenant { get; init; } = "";

    /// <summary>
    /// What allows each user, by the key of the user. It is empty if nobody may do the action.
    /// </summary>
    public IReadOnlyDictionary<
        string,
        IReadOnlyList<AuthorizedUserAssignment>
    > Users { get; init; } =
        ReadOnlyDictionary<string, IReadOnlyList<AuthorizedUserAssignment>>.Empty;

    internal static AuthorizedUsers ReadJson(JsonInput json)
    {
        var fields = json.Object("AuthorizedUsers");
        var users = fields.Required(
            "users",
            JsonInput.Map(JsonInput.List(AuthorizedUserAssignment.ReadJson))
        );
        return new()
        {
            Resource = fields.Required("resource", JsonInput.Text),
            Tenant = fields.Required("tenant", JsonInput.Text),
            // Nothing allows a user who has no assignment.
            Users = users
                .Where(user => user.Value.Count > 0)
                .ToDictionary(user => user.Key, user => user.Value)
                .AsReadOnly(),
        };
    }

    /// <summary>Returns the values for a log.</summary>
    public override string ToString() =>
        new ModelText("AuthorizedUsers")
            .Add("Resource", Resource)
            .Add("Tenant", Tenant)
            .Add("Users", Users)
            .ToString();
}
