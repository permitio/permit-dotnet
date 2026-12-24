// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.AccessRequests.ListAsync</c> or
/// <c>permit.Elements.ListAccessRequestsAsync</c>.
/// </summary>
/// <remarks>
/// Early access: the API may change, and this type with it, also in a minor release.
/// </remarks>
public sealed record AccessRequestListItem
{
    /// <summary>Details of the access request, including the resource and tenant.</summary>
    public AccessRequestDetails Details { get; init; } = new();

    /// <summary>Date and time when the access request was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Unique id of the environment that the access request belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the access request.</summary>
    public string Id { get; init; } = "";

    /// <summary>Unique id of the organization that the access request belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>Unique id of the project that the access request belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>Optional business justification provided by the user requesting access.</summary>
    public string? Reason { get; init; }

    /// <summary>Email of the user that is requesting the access.</summary>
    public string? RequestingUserEmail { get; init; }

    /// <summary>First name of the user that is requesting the access.</summary>
    public string? RequestingUserFirstName { get; init; }

    /// <summary>Optional id of the user that is requesting the access.</summary>
    public string? RequestingUserId { get; init; }

    /// <summary>Last name of the user that is requesting the access.</summary>
    public string? RequestingUserLastName { get; init; }

    /// <summary>When the access request was reviewed.</summary>
    public DateTimeOffset? ReviewedAt { get; init; }

    /// <summary>Comment provided by the reviewer_user_id.</summary>
    public string? ReviewerComment { get; init; }

    /// <summary>Optional id of the user who review the access request.</summary>
    public string? ReviewerUserId { get; init; }

    /// <summary>Current status of the access request.</summary>
    public RequestStatus Status { get; init; }

    /// <summary>The type.</summary>
    public RequestType Type { get; init; } = RequestType.AccessRequest;

    /// <summary>
    /// Date and time when the access request was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    internal static AccessRequestListItem ReadJson(JsonInput json)
    {
        var fields = json.Object("AccessRequestListItem");
        return new()
        {
            Details = fields.Required("access_request_details", AccessRequestDetails.ReadJson),
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            Reason = fields.Optional("reason", JsonInput.Text),
            RequestingUserEmail = fields.Optional("requesting_user_email", JsonInput.Text),
            RequestingUserFirstName = fields.Optional("requesting_user_first_name", JsonInput.Text),
            RequestingUserId = fields.Optional("requesting_user_id", JsonInput.Text),
            RequestingUserLastName = fields.Optional("requesting_user_last_name", JsonInput.Text),
            ReviewedAt = fields.OptionalValue("reviewed_at", JsonInput.Time),
            ReviewerComment = fields.Optional("reviewer_comment", JsonInput.Text),
            ReviewerUserId = fields.Optional("reviewer_user_id", JsonInput.Text),
            Status = fields.Required("status", RequestStatus.ReadJson),
            Type = fields.OptionalValue("type", RequestType.ReadJson) ?? RequestType.AccessRequest,
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AccessRequestListItem")
            .Add("Details", Details)
            .Add("CreatedAt", CreatedAt)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("OrganizationId", OrganizationId)
            .Add("ProjectId", ProjectId)
            .Add("Reason", Reason)
            .Redact("RequestingUserEmail", RequestingUserEmail)
            .Redact("RequestingUserFirstName", RequestingUserFirstName)
            .Add("RequestingUserId", RequestingUserId)
            .Redact("RequestingUserLastName", RequestingUserLastName)
            .Add("ReviewedAt", ReviewedAt)
            .Add("ReviewerComment", ReviewerComment)
            .Add("ReviewerUserId", ReviewerUserId)
            .Add("Status", Status)
            .Add("Type", Type)
            .Add("UpdatedAt", UpdatedAt)
            .ToString();
}
