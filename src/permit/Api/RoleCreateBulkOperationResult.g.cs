// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Returned by <c>permit.Roles.BulkReplaceAsync</c>.</summary>
public sealed record RoleCreateBulkOperationResult
{
    /// <summary>
    /// The keys of the roles that the API created, such as <c>admin</c>, or <c>document#editor</c>
    /// for a role of a resource.
    /// </summary>
    public IReadOnlyList<string> Created { get; init; } = [];

    /// <summary>
    /// The keys of the roles that the API changed, in the same form as <c>Created</c>.
    /// </summary>
    public IReadOnlyList<string> Updated { get; init; } = [];

    internal static RoleCreateBulkOperationResult ReadJson(JsonInput json)
    {
        var fields = json.Object("RoleCreateBulkOperationResult");
        return new()
        {
            Created = fields.Required("created", JsonInput.List(JsonInput.Text)),
            Updated = fields.Required("updated", JsonInput.List(JsonInput.Text)),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("RoleCreateBulkOperationResult")
            .Add("Created", Created)
            .Add("Updated", Updated)
            .ToString();
}
