// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="EnvironmentCopyScope"/>.</summary>
public sealed record EnvironmentCopyScopeFilters
{
    /// <summary>
    /// Objects to exclude: an object whose key matches any of these patterns is not copied, even
    /// when an include pattern matches it. Patterns match object keys case-sensitively; <c>*</c> is
    /// the only wildcard, and <c>_</c>, <c>%</c> and <c>\</c> match themselves.
    /// <c>custom_policies</c> patterns match file paths instead.
    /// </summary>
    public IReadOnlyList<string>? Exclude { get; init; }

    /// <summary>
    /// Objects to include: an object is included when its key matches any of these patterns, or
    /// when none is given. Patterns match object keys case-sensitively; <c>*</c> is the only
    /// wildcard, and <c>_</c>, <c>%</c> and <c>\</c> match themselves. <c>custom_policies</c>
    /// patterns match file paths instead.
    /// </summary>
    public IReadOnlyList<string>? Include { get; init; }

    internal static void WriteJson(JsonOutput json, EnvironmentCopyScopeFilters value)
    {
        var fields = json.Object("EnvironmentCopyScopeFilters");
        fields.Optional("exclude", value.Exclude, JsonOutput.List<string>(JsonOutput.Text));
        fields.Optional("include", value.Include, JsonOutput.List<string>(JsonOutput.Text));
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("EnvironmentCopyScopeFilters")
            .Add("Exclude", Exclude)
            .Add("Include", Include)
            .ToString();
}
