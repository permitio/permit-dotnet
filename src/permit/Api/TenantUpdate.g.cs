// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.Tenants.UpdateAsync</c>.</summary>
public sealed record TenantUpdate
{
    /// <summary>
    /// Arbitrary tenant attributes that will be used to enforce attribute-based access control
    /// policies.
    /// </summary>
    /// <remarks>The client refuses a number of 2^64 or more. Send it as a text.</remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>
    /// Removes the attributes. A null <see cref="Attributes"/> alone changes nothing.
    /// </summary>
    public bool ClearAttributes { get; init; }

    /// <summary>An optional longer description of the tenant.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// Removes the description. A null <see cref="Description"/> alone changes nothing.
    /// </summary>
    public bool ClearDescription { get; init; }

    /// <summary>A descriptive name for the tenant.</summary>
    public string? Name { get; init; }

    internal static void WriteJson(JsonOutput json, TenantUpdate value)
    {
        var fields = json.Object("TenantUpdate");
        fields.Optional(
            "attributes",
            value.Attributes,
            value.ClearAttributes,
            JsonOutput.StoredObject
        );
        fields.Optional("description", value.Description, value.ClearDescription, JsonOutput.Text);
        fields.Optional("name", value.Name, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("TenantUpdate")
            .Redact("Attributes", Attributes)
            .AddFlag("ClearAttributes", ClearAttributes)
            .Add("Description", Description)
            .AddFlag("ClearDescription", ClearDescription)
            .Add("Name", Name)
            .ToString();
}
