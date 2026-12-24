// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ConditionSets.UpdateAsync</c>.</summary>
public sealed record ConditionSetUpdate
{
    /// <summary>
    /// Each object has exactly one key: an attribute such as <c>user.plan</c>, or <c>allOf</c>,
    /// <c>anyOf</c> or <c>not</c>. To combine conditions, put them in the list of <c>allOf</c> or
    /// <c>anyOf</c>. Emptying the conditions does not take access away, see
    /// <c>permit.ConditionSets.UpdateAsync</c>. An empty <c>anyOf</c> or <c>allOf</c> is no
    /// condition, and excludes nothing: a resource set that has no other condition holds every
    /// resource of its type. Check a list that can be empty before you build an <c>anyOf</c> from
    /// it.
    /// </summary>
    /// <remarks>
    /// <para>A boolean expression that consists of multiple conditions, with and/or logic.</para>
    /// <para>The client refuses a number of 2^64 or more. Send it as a text.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? Conditions { get; init; }

    /// <summary>An optional longer description of the set.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// Removes the description. A null <see cref="Description"/> alone changes nothing.
    /// </summary>
    public bool ClearDescription { get; init; }

    /// <summary>
    /// A descriptive name for the set, i.e: 'US based employees' or 'Users behind VPN'.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// The ID of the parent. The parent has the same type, and is for the same resource.
    /// </summary>
    /// <remarks>Parent Condition Set.</remarks>
    public string? ParentId { get; init; }

    /// <summary>
    /// Removes the parent ID. A null <see cref="ParentId"/> alone changes nothing.
    /// </summary>
    public bool ClearParentId { get; init; }

    internal static void WriteJson(JsonOutput json, ConditionSetUpdate value)
    {
        var fields = json.Object("ConditionSetUpdate");
        fields.Optional("conditions", value.Conditions, JsonOutput.StoredObject);
        fields.Optional("description", value.Description, value.ClearDescription, JsonOutput.Text);
        fields.Optional("name", value.Name, JsonOutput.Text);
        fields.Optional("parent_id", value.ParentId, value.ClearParentId, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ConditionSetUpdate")
            .Add("Conditions", Conditions)
            .Add("Description", Description)
            .AddFlag("ClearDescription", ClearDescription)
            .Add("Name", Name)
            .Add("ParentId", ParentId)
            .AddFlag("ClearParentId", ClearParentId)
            .ToString();
}
