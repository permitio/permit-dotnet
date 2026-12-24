// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ResourceInstances.UpdateAsync</c>.</summary>
public sealed record ResourceInstanceUpdate
{
    /// <summary>
    /// The attributes of the object, for attribute-based rules. Permit uses the name <c>type</c>
    /// itself. Do not use it for an attribute of a resource.
    /// </summary>
    /// <remarks>
    /// <para>Arbitrary resource attributes that will be used to enforce attribute-based access
    /// control policies.</para>
    /// <para>The client refuses a number of 2^64 or more. Send it as a text.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? Attributes { get; init; }

    /// <summary>
    /// Removes the attributes. A null <see cref="Attributes"/> alone changes nothing.
    /// </summary>
    public bool ClearAttributes { get; init; }

    internal static void WriteJson(JsonOutput json, ResourceInstanceUpdate value)
    {
        var fields = json.Object("ResourceInstanceUpdate");
        fields.Optional(
            "attributes",
            value.Attributes,
            value.ClearAttributes,
            JsonOutput.StoredObject
        );
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ResourceInstanceUpdate")
            .Redact("Attributes", Attributes)
            .AddFlag("ClearAttributes", ClearAttributes)
            .ToString();
}
