// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Returned by <c>permit.RoleAssignments.BulkAssignAsync</c>.</summary>
public sealed record BulkRoleAssignmentReport
{
    /// <summary>The assignments created.</summary>
    public long AssignmentsCreated { get; init; }

    internal static BulkRoleAssignmentReport ReadJson(JsonInput json)
    {
        var fields = json.Object("BulkRoleAssignmentReport");
        return new()
        {
            AssignmentsCreated = fields.OptionalValue(
                "assignments_created",
                JsonInput.Integer
            ) ?? 0,
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("BulkRoleAssignmentReport")
            .Add("AssignmentsCreated", AssignmentsCreated)
            .ToString();
}
