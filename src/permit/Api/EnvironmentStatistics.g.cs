// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="EnvironmentWithStatistics"/>.</summary>
public sealed record EnvironmentStatistics
{
    /// <summary>The value of <c>has_decision_logs</c>.</summary>
    public bool HasDecisionLogs { get; init; }

    /// <summary>
    /// The number of users who were active in this month. It can be a few hours old.
    /// </summary>
    public long Mau { get; init; }

    /// <summary>
    /// The number of actions that all resources have. It does not count roles, permissions or
    /// rules.
    /// </summary>
    public long Policies { get; init; }

    /// <summary>The number of resources, without the built-in ones.</summary>
    public long Resources { get; init; }

    /// <summary>The roles.</summary>
    public long Roles { get; init; }

    /// <summary>The tenants.</summary>
    public long Tenants { get; init; }

    /// <summary>The users.</summary>
    public long Users { get; init; }

    internal static EnvironmentStatistics ReadJson(JsonInput json)
    {
        var fields = json.Object("EnvironmentStatistics");
        return new()
        {
            HasDecisionLogs = fields.Required("has_decision_logs", JsonInput.Boolean),
            Mau = fields.Required("mau", JsonInput.Integer),
            Policies = fields.Required("policies", JsonInput.Integer),
            Resources = fields.Required("resources", JsonInput.Integer),
            Roles = fields.Required("roles", JsonInput.Integer),
            Tenants = fields.Required("tenants", JsonInput.Integer),
            Users = fields.Required("users", JsonInput.Integer),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("EnvironmentStatistics")
            .Add("HasDecisionLogs", HasDecisionLogs)
            .Add("Mau", Mau)
            .Add("Policies", Policies)
            .Add("Resources", Resources)
            .Add("Roles", Roles)
            .Add("Tenants", Tenants)
            .Add("Users", Users)
            .ToString();
}
