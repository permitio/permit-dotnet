// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ConditionSets.CreateAsync</c>.</summary>
public sealed record ConditionSetCreate
{
    /// <summary>
    /// For example <c>{"allOf": [{"user.age": {"greater-than": 18}}]}</c>. Each object has exactly
    /// one key: an attribute such as <c>user.plan</c>, or <c>allOf</c>, <c>anyOf</c> or <c>not</c>.
    /// To combine conditions, put them in the list of <c>allOf</c> or <c>anyOf</c>. The API refuses
    /// a new set without conditions. An empty <c>anyOf</c> or <c>allOf</c> is no condition, and
    /// excludes nothing: a resource set that has no other condition holds every resource of its
    /// type. Check a list that can be empty before you build an <c>anyOf</c> from it.
    /// </summary>
    /// <remarks>
    /// <para>A boolean expression that consists of multiple conditions, with and/or logic.</para>
    /// <para>The client refuses a number of 2^64 or more. Send it as a text.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? Conditions { get; init; }

    /// <summary>An optional longer description of the set.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// A unique id by which Permit will identify the condition set. The key will be used as the
    /// generated rego rule name.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>
    /// A descriptive name for the set, i.e: 'US based employees' or 'Users behind VPN'.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// The ID of the parent, not its key. The parent has the same type, and is for the same
    /// resource.
    /// </summary>
    /// <remarks>Parent Condition Set.</remarks>
    public string? ParentId { get; init; }

    /// <summary>The key or ID of the resource. A resource set needs it.</summary>
    /// <remarks>For ResourceSets, the id of the base resource.</remarks>
    public string? ResourceId { get; init; }

    /// <summary>If you leave it out, the set is a user set.</summary>
    /// <remarks>The type of the set: UserSet or ResourceSet.</remarks>
    public ConditionSetType? Type { get; init; }

    internal static void WriteJson(JsonOutput json, ConditionSetCreate value)
    {
        var fields = json.Object("ConditionSetCreate");
        fields.Optional("conditions", value.Conditions, JsonOutput.StoredObject);
        fields.Optional("description", value.Description, JsonOutput.Text);
        fields.Required("key", value.Key, JsonOutput.Text);
        fields.Required("name", value.Name, JsonOutput.Text);
        fields.Optional("parent_id", value.ParentId, JsonOutput.Text);
        fields.Optional("resource_id", value.ResourceId, JsonOutput.Text);
        fields.Optional("type", value.Type, ConditionSetType.WriteJson);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ConditionSetCreate")
            .Add("Conditions", Conditions)
            .Add("Description", Description)
            .Add("Key", Key)
            .Add("Name", Name)
            .Add("ParentId", ParentId)
            .Add("ResourceId", ResourceId)
            .Add("Type", Type)
            .ToString();
}
