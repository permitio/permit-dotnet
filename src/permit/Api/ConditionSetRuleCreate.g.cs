// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Sent by <c>permit.ConditionSetRules.CreateAsync</c>.</summary>
public sealed record ConditionSetRuleCreate
{
    /// <summary>
    /// If True, will set the condition set rule to the resource's autogen resource-set.
    /// </summary>
    public bool? IsResource { get; init; }

    /// <summary>If True, will set the condition set rule to the role's autogen user-set.</summary>
    public bool? IsRole { get; init; }

    /// <summary>
    /// The permission that will be granted to the userset *on* the resourceset. The permission can
    /// be either a resource action id, or <c>{resource_key}:{action_key}</c>, i.e: the "permission
    /// name".
    /// </summary>
    public required string Permission { get; init; }

    /// <summary>
    /// The resourceset that represents the resources that are granted for access, i.e: all the
    /// resources matching this rule can be accessed by the userset to perform the granted
    /// *permission*.
    /// </summary>
    public required string ResourceSet { get; init; }

    /// <summary>
    /// The userset that will be given permission, i.e: all the users matching this rule will be
    /// given the specified permission.
    /// </summary>
    public required string UserSet { get; init; }

    internal static void WriteJson(JsonOutput json, ConditionSetRuleCreate value)
    {
        var fields = json.Object("ConditionSetRuleCreate");
        fields.Optional("is_resource", value.IsResource, JsonOutput.Boolean);
        fields.Optional("is_role", value.IsRole, JsonOutput.Boolean);
        fields.Required("permission", value.Permission, JsonOutput.Text);
        fields.Required("resource_set", value.ResourceSet, JsonOutput.Text);
        fields.Required("user_set", value.UserSet, JsonOutput.Text);
        fields.End();
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ConditionSetRuleCreate")
            .Add("IsResource", IsResource)
            .Add("IsRole", IsRole)
            .Add("Permission", Permission)
            .Add("ResourceSet", ResourceSet)
            .Add("UserSet", UserSet)
            .ToString();
}
