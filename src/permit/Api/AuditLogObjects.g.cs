// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>A part of <see cref="AuditLogDetailedRead"/>.</summary>
public sealed record AuditLogObjects
{
    /// <summary>The action object.</summary>
    public AuditLogAction? ActionObject { get; init; }

    /// <summary>The environment object.</summary>
    public IReadOnlyDictionary<string, JsonElement>? EnvironmentObject { get; init; }

    /// <summary>The organization object.</summary>
    public IReadOnlyDictionary<string, JsonElement>? OrganizationObject { get; init; }

    /// <summary>The PDP config object.</summary>
    public IReadOnlyDictionary<string, JsonElement>? PdpConfigObject { get; init; }

    /// <summary>The project object.</summary>
    public IReadOnlyDictionary<string, JsonElement>? ProjectObject { get; init; }

    /// <summary>The resource type object.</summary>
    public AuditLogResource? ResourceTypeObject { get; init; }

    /// <summary>The tenant object.</summary>
    public AuditLogTenant? TenantObject { get; init; }

    /// <summary>The user object.</summary>
    public AuditLogUser? UserObject { get; init; }

    internal static AuditLogObjects ReadJson(JsonInput json)
    {
        var fields = json.Object("AuditLogObjects");
        return new()
        {
            ActionObject = fields.Optional("action_object", AuditLogAction.ReadJson),
            EnvironmentObject = fields.Optional("environment_object", JsonInput.AnyObject),
            OrganizationObject = fields.Optional("organization_object", JsonInput.AnyObject),
            PdpConfigObject = fields.Optional("pdp_config_object", JsonInput.AnyObject),
            ProjectObject = fields.Optional("project_object", JsonInput.AnyObject),
            ResourceTypeObject = fields.Optional("resource_type_object", AuditLogResource.ReadJson),
            TenantObject = fields.Optional("tenant_object", AuditLogTenant.ReadJson),
            UserObject = fields.Optional("user_object", AuditLogUser.ReadJson),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AuditLogObjects")
            .Add("ActionObject", ActionObject)
            .Redact("EnvironmentObject", EnvironmentObject)
            .Redact("OrganizationObject", OrganizationObject)
            .Redact("PdpConfigObject", PdpConfigObject)
            .Redact("ProjectObject", ProjectObject)
            .Add("ResourceTypeObject", ResourceTypeObject)
            .Add("TenantObject", TenantObject)
            .Add("UserObject", UserObject)
            .ToString();
}
