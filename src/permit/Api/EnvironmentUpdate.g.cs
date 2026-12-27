// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Environments.UpdateAsync</c>.</summary>
public sealed record EnvironmentUpdate
{
    /// <summary>When using gitops feature, an optional branch name for the environment.</summary>
    public string? CustomBranchName { get; init; }

    /// <summary>
    /// Removes the custom branch name. A null <see cref="CustomBranchName"/> alone changes nothing.
    /// </summary>
    public bool ClearCustomBranchName { get; init; }

    /// <summary>An optional longer description of the environment.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// Removes the description. A null <see cref="Description"/> alone changes nothing.
    /// </summary>
    public bool ClearDescription { get; init; }

    /// <summary>Jwks for element frontend only login.</summary>
    public JwksConfig? Jwks { get; init; }

    /// <summary>Removes the JWKS. A null <see cref="Jwks"/> alone changes nothing.</summary>
    public bool ClearJwks { get; init; }

    /// <summary>The name of the environment.</summary>
    public string? Name { get; init; }

    /// <summary>The settings for this environment.</summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? Settings { get; init; }

    /// <summary>
    /// Removes the settings. A null <see cref="Settings"/> alone changes nothing.
    /// </summary>
    public bool ClearSettings { get; init; }

    internal static void WriteJson(JsonOutput json, EnvironmentUpdate value)
    {
        var fields = json.Object("EnvironmentUpdate");
        fields.Optional(
            "custom_branch_name",
            value.CustomBranchName,
            value.ClearCustomBranchName,
            JsonOutput.Text
        );
        fields.Optional("description", value.Description, value.ClearDescription, JsonOutput.Text);
        fields.Optional("jwks", value.Jwks, value.ClearJwks, JwksConfig.WriteJson);
        fields.Optional("name", value.Name, JsonOutput.Text);
        fields.Optional("settings", value.Settings, value.ClearSettings, JsonOutput.StoredObject);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("EnvironmentUpdate")
            .Add("CustomBranchName", CustomBranchName)
            .AddFlag("ClearCustomBranchName", ClearCustomBranchName)
            .Add("Description", Description)
            .AddFlag("ClearDescription", ClearDescription)
            .Add("Jwks", Jwks)
            .AddFlag("ClearJwks", ClearJwks)
            .Add("Name", Name)
            .Redact("Settings", Settings)
            .AddFlag("ClearSettings", ClearSettings)
            .ToString();
}
