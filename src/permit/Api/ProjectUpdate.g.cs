// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Projects.UpdateAsync</c>.</summary>
public sealed record ProjectUpdate
{
    /// <summary>The id of the policy repo to use for this project.</summary>
    public string? ActivePolicyRepoId { get; init; }

    /// <summary>
    /// Removes the active policy repo ID. A null <see cref="ActivePolicyRepoId"/> alone changes
    /// nothing.
    /// </summary>
    public bool ClearActivePolicyRepoId { get; init; }

    /// <summary>A longer description outlining the project objectives.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// Removes the description. A null <see cref="Description"/> alone changes nothing.
    /// </summary>
    public bool ClearDescription { get; init; }

    /// <summary>The name of the project.</summary>
    public string? Name { get; init; }

    /// <summary>The settings for this project.</summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? Settings { get; init; }

    /// <summary>
    /// Removes the settings. A null <see cref="Settings"/> alone changes nothing.
    /// </summary>
    public bool ClearSettings { get; init; }

    internal static void WriteJson(JsonOutput json, ProjectUpdate value)
    {
        var fields = json.Object("ProjectUpdate");
        fields.Optional(
            "active_policy_repo_id",
            value.ActivePolicyRepoId,
            value.ClearActivePolicyRepoId,
            JsonOutput.Text
        );
        fields.Optional("description", value.Description, value.ClearDescription, JsonOutput.Text);
        fields.Optional("name", value.Name, JsonOutput.Text);
        fields.Optional("settings", value.Settings, value.ClearSettings, JsonOutput.StoredObject);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ProjectUpdate")
            .Add("ActivePolicyRepoId", ActivePolicyRepoId)
            .AddFlag("ClearActivePolicyRepoId", ClearActivePolicyRepoId)
            .Add("Description", Description)
            .AddFlag("ClearDescription", ClearDescription)
            .Add("Name", Name)
            .Redact("Settings", Settings)
            .AddFlag("ClearSettings", ClearSettings)
            .ToString();
}
