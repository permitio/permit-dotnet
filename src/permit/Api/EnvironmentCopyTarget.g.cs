// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="EnvironmentCopy"/>.</summary>
public sealed record EnvironmentCopyTarget
{
    /// <summary>Identifier of an existing environment to copy into.</summary>
    public string? Existing { get; init; }

    /// <summary>
    /// Description of the environment to create. This environment must not already exist.
    /// </summary>
    public EnvironmentCreate? NewEnvironment { get; init; }

    internal static void WriteJson(JsonOutput json, EnvironmentCopyTarget value)
    {
        var fields = json.Object("EnvironmentCopyTarget");
        fields.Optional("existing", value.Existing, JsonOutput.Text);
        fields.Optional("new", value.NewEnvironment, EnvironmentCreate.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("EnvironmentCopyTarget")
            .Add("Existing", Existing)
            .Add("NewEnvironment", NewEnvironment)
            .ToString();
}
