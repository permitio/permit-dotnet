// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// Returned by <c>permit.ApiKeys.CreateAsync</c>, <c>permit.ApiKeys.GetAsync</c>,
/// <c>permit.ApiKeys.GetEnvironmentKeyAsync</c> and 2 more.
/// </summary>
public sealed record ApiKeyRead
{
    /// <summary>The access level.</summary>
    public MemberAccessLevel AccessLevel { get; init; } = MemberAccessLevel.Admin;

    /// <summary>The value of <c>created_at</c>.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>The environment.</summary>
    public EnvironmentRead? Environment { get; init; }

    /// <summary>The environment ID.</summary>
    public string? EnvironmentId { get; init; }

    /// <summary>The ID.</summary>
    public string Id { get; init; } = "";

    /// <summary>The value of <c>last_used_at</c>.</summary>
    public DateTimeOffset? LastUsedAt { get; init; }

    /// <summary>The name.</summary>
    public string? Name { get; init; }

    /// <summary>The object type.</summary>
    public ApiKeyObjectType ObjectType { get; init; } = ApiKeyObjectType.Env;

    /// <summary>The organization ID.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>The owner type.</summary>
    public ApiKeyOwnerType OwnerType { get; init; }

    /// <summary>The project.</summary>
    public ProjectRead? Project { get; init; }

    /// <summary>The project ID.</summary>
    public string? ProjectId { get; init; }

    /// <summary>
    /// The API key itself. A list of keys leaves it out, see <c>permit.ApiKeys.GetAsync</c>.
    /// </summary>
    public Secret? Secret { get; init; }

    internal static ApiKeyRead ReadJson(JsonInput json)
    {
        var fields = json.Object("ApiKeyRead");
        return new()
        {
            AccessLevel = fields.OptionalValue(
                "access_level",
                MemberAccessLevel.ReadJson
            ) ?? MemberAccessLevel.Admin,
            CreatedAt = fields.Required("created_at", JsonInput.Time),
            Environment = fields.Optional("env", EnvironmentRead.ReadJson),
            EnvironmentId = fields.Optional("environment_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            LastUsedAt = fields.OptionalValue("last_used_at", JsonInput.Time),
            Name = fields.Optional("name", JsonInput.Text),
            ObjectType = fields.OptionalValue(
                "object_type",
                ApiKeyObjectType.ReadJson
            ) ?? ApiKeyObjectType.Env,
            OrganizationId = fields.Required("organization_id", JsonInput.Text),
            OwnerType = fields.Required("owner_type", ApiKeyOwnerType.ReadJson),
            Project = fields.Optional("project", ProjectRead.ReadJson),
            ProjectId = fields.Optional("project_id", JsonInput.Text),
            Secret = fields.Optional("secret", Api.Secret.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ApiKeyRead")
            .Add("AccessLevel", AccessLevel)
            .Add("CreatedAt", CreatedAt)
            .Add("Environment", Environment)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Add("LastUsedAt", LastUsedAt)
            .Add("Name", Name)
            .Add("ObjectType", ObjectType)
            .Add("OrganizationId", OrganizationId)
            .Add("OwnerType", OwnerType)
            .Add("Project", Project)
            .Add("ProjectId", ProjectId)
            .Add("Secret", Secret)
            .ToString();
}
