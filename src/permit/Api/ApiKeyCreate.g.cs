// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ApiKeys.CreateAsync</c>.</summary>
public sealed record ApiKeyCreate
{
    /// <summary>If you leave it out, the key gets <c>admin</c> access.</summary>
    public MemberAccessLevel? AccessLevel { get; init; }

    /// <summary>The environment ID.</summary>
    public string? EnvironmentId { get; init; }

    /// <summary>The name.</summary>
    public string? Name { get; init; }

    /// <summary>
    /// If you leave it out, the key is for one environment, and needs the ID of the project and of
    /// the environment.
    /// </summary>
    public ApiKeyObjectType? ObjectType { get; init; }

    /// <summary>The organization ID.</summary>
    public required string OrganizationId { get; init; }

    /// <summary>If you leave it out, it is <c>member</c>.</summary>
    public ApiKeyOwnerType? OwnerType { get; init; }

    /// <summary>The project ID.</summary>
    public string? ProjectId { get; init; }

    internal static void WriteJson(JsonOutput json, ApiKeyCreate value)
    {
        var fields = json.Object("ApiKeyCreate");
        fields.Optional("access_level", value.AccessLevel, MemberAccessLevel.WriteJson);
        fields.Optional("environment_id", value.EnvironmentId, JsonOutput.Text);
        fields.Optional("name", value.Name, JsonOutput.Text);
        fields.Optional("object_type", value.ObjectType, ApiKeyObjectType.WriteJson);
        fields.Required("organization_id", value.OrganizationId, JsonOutput.Text);
        fields.Optional("owner_type", value.OwnerType, ApiKeyOwnerType.WriteJson);
        fields.Optional("project_id", value.ProjectId, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ApiKeyCreate")
            .Add("AccessLevel", AccessLevel)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Name", Name)
            .Add("ObjectType", ObjectType)
            .Add("OrganizationId", OrganizationId)
            .Add("OwnerType", OwnerType)
            .Add("ProjectId", ProjectId)
            .ToString();
}
