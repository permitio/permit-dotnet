// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Projects.CreateAsync</c>.</summary>
public sealed record ProjectCreate
{
    /// <summary>The id of the policy repo to use for this project.</summary>
    public string? ActivePolicyRepoId { get; init; }

    /// <summary>A longer description outlining the project objectives.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// If it is null, the project gets environments with the keys <c>dev</c> and <c>production</c>.
    /// </summary>
    /// <remarks>
    /// The initial environments to create for this project. By default, 'Development' and
    /// 'Production' are created, specify [] (empty list) to skip that.
    /// </remarks>
    public IReadOnlyList<EnvironmentCreate>? InitialEnvironments { get; init; }

    /// <summary>
    /// A URL-friendly name of the project (i.e: slug). You will be able to query later using this
    /// key instead of the id (UUID) of the project.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>The name of the project.</summary>
    public required string Name { get; init; }

    /// <summary>The settings for this project.</summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? Settings { get; init; }

    /// <summary>
    /// Optional namespace for URNs. If empty, URNs will be generated from project key.
    /// </summary>
    public string? UrnNamespace { get; init; }

    internal static void WriteJson(JsonOutput json, ProjectCreate value)
    {
        var fields = json.Object("ProjectCreate");
        fields.Optional("active_policy_repo_id", value.ActivePolicyRepoId, JsonOutput.Text);
        fields.Optional("description", value.Description, JsonOutput.Text);
        fields.Optional(
            "initial_environments",
            value.InitialEnvironments,
            JsonOutput.List<EnvironmentCreate>(EnvironmentCreate.WriteJson)
        );
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("name", value.Name, JsonOutput.Text);
        fields.Optional("settings", value.Settings, JsonOutput.StoredObject);
        fields.Optional("urn_namespace", value.UrnNamespace, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ProjectCreate")
            .Add("ActivePolicyRepoId", ActivePolicyRepoId)
            .Add("Description", Description)
            .Add("InitialEnvironments", InitialEnvironments)
            .Add("Key", Key)
            .Add("Name", Name)
            .Redact("Settings", Settings)
            .Add("UrnNamespace", UrnNamespace)
            .ToString();
}
