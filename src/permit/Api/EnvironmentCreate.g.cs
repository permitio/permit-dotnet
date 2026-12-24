// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Environments.CreateAsync</c>.</summary>
public sealed record EnvironmentCreate
{
    /// <summary>When using gitops feature, an optional branch name for the environment.</summary>
    public string? CustomBranchName { get; init; }

    /// <summary>An optional longer description of the environment.</summary>
    public string? Description { get; init; }

    /// <summary>Jwks for element frontend only login.</summary>
    public JwksConfig? Jwks { get; init; }

    /// <summary>
    /// A URL-friendly name of the environment (i.e: slug). You will be able to query later using
    /// this key instead of the id (UUID) of the environment.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>The name of the environment.</summary>
    public required string Name { get; init; }

    /// <summary>The settings for this environment.</summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? Settings { get; init; }

    internal static void WriteJson(JsonOutput json, EnvironmentCreate value)
    {
        var fields = json.Object("EnvironmentCreate");
        fields.Optional("custom_branch_name", value.CustomBranchName, JsonOutput.Text);
        fields.Optional("description", value.Description, JsonOutput.Text);
        fields.Optional("jwks", value.Jwks, JwksConfig.WriteJson);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("name", value.Name, JsonOutput.Text);
        fields.Optional("settings", value.Settings, JsonOutput.StoredObject);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("EnvironmentCreate")
            .Add("CustomBranchName", CustomBranchName)
            .Add("Description", Description)
            .Add("Jwks", Jwks)
            .Add("Key", Key)
            .Add("Name", Name)
            .Redact("Settings", Settings)
            .ToString();
}
