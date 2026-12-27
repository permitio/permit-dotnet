// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Returned by <c>permit.RoleAssignments.BulkUnassignAsync</c>.</summary>
public sealed record BulkRoleUnassignmentReport
{
    /// <summary>The assignments removed.</summary>
    public long AssignmentsRemoved { get; init; }

    internal static BulkRoleUnassignmentReport ReadJson(JsonInput json)
    {
        var fields = json.Object("BulkRoleUnassignmentReport");
        return new()
        {
            AssignmentsRemoved = fields.OptionalValue(
                "assignments_removed",
                JsonInput.Integer
            ) ?? 0,
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("BulkRoleUnassignmentReport")
            .Add("AssignmentsRemoved", AssignmentsRemoved)
            .ToString();
}
