// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.ConditionSetRules.CreateAsync</c> or
/// <c>permit.ConditionSetRules.ListAsync</c>.
/// </summary>
public sealed record ConditionSetRuleRead
{
    /// <summary>Date and time when the condition set rule was created (ISO_8601 format).</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Unique id of the environment that the condition set rule belongs to.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>Unique id of the condition set rule.</summary>
    public string Id { get; init; } = "";

    /// <summary>A unique id by which Permit will identify this condition set rule.</summary>
    public string Key { get; init; } = "";

    /// <summary>Unique id of the organization that the condition set rule belongs to.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>
    /// A permission that is currently granted to the userset *on* the resourceset.
    /// </summary>
    public string Permission { get; init; } = "";

    /// <summary>Unique id of the project that the condition set rule belongs to.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>
    /// The resourceset that represents the resources that are currently granted for access, i.e:
    /// all the resources matching this rule can be accessed by the userset to perform the granted
    /// *permission*.
    /// </summary>
    public string ResourceSet { get; init; } = "";

    /// <summary>
    /// Date and time when the condition set rule was last updated/modified (ISO_8601 format).
    /// </summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// The userset that is currently granted permissions, i.e: all the users matching this rule are
    /// granted the permission on the resourceset.
    /// </summary>
    public string UserSet { get; init; } = "";

    internal static ConditionSetRuleRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ConditionSetRuleRead");
        return new()
        {
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            EnvironmentId = fields.Required("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Key = fields.Required("key", JsonInput.Text),
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            Permission = fields.Required("permission", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            ResourceSet = fields.Required("resource_set", JsonInput.Text),
            UpdatedAt = fields.Required("updated_at", JsonInput.Time),
            UserSet = fields.Required("user_set", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ConditionSetRuleRead")
            .Add("CreatedAt", CreatedAt)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("Key", Key)
            .Add("OrganizationId", OrganizationId)
            .Add("Permission", Permission)
            .Add("ProjectId", ProjectId)
            .Add("ResourceSet", ResourceSet)
            .Add("UpdatedAt", UpdatedAt)
            .Add("UserSet", UserSet)
            .ToString();
}
