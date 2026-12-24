// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Collections.ObjectModel;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>Returned by <c>permit.AuditLogs.GetAsync</c>.</summary>
public sealed record AuditLogDetailedRead
{
    /// <summary>The action.</summary>
    public string? Action { get; init; }

    /// <summary>The context.</summary>
    public JsonElement? Context { get; init; }

    /// <summary>The value of <c>decision</c>.</summary>
    public bool? Decision { get; init; }

    /// <summary>The environment ID.</summary>
    public string EnvironmentId { get; init; } = "";

    /// <summary>The ID.</summary>
    public string Id { get; init; } = "";

    /// <summary>The input.</summary>
    public JsonElement? Input { get; init; }

    /// <summary>The API no longer fills them, so in a new audit log each of them is null.</summary>
    public AuditLogObjects? Objects { get; init; }

    /// <summary>The organization ID.</summary>
    public string OrganizationId { get; init; } = "";

    /// <summary>The PDP config ID.</summary>
    public string? PdpConfigId { get; init; }

    /// <summary>The project ID.</summary>
    public string ProjectId { get; init; } = "";

    /// <summary>The query.</summary>
    public string? Query { get; init; }

    /// <summary>The raw data.</summary>
    public IReadOnlyDictionary<string, JsonElement> RawData { get; init; } =
        ReadOnlyDictionary<string, JsonElement>.Empty;

    /// <summary>The resource type.</summary>
    public string? ResourceType { get; init; }

    /// <summary>The result.</summary>
    public JsonElement? Result { get; init; }

    /// <summary>The tenant.</summary>
    public string? Tenant { get; init; }

    /// <summary>The value of <c>timestamp</c>.</summary>
    public DateTimeOffset Timestamp { get; init; }

    /// <summary>The user email.</summary>
    public string? UserEmail { get; init; }

    /// <summary>The user key.</summary>
    public string? UserKey { get; init; }

    /// <summary>The user name.</summary>
    public string? UserName { get; init; }

    internal static AuditLogDetailedRead ReadJson(JsonInput json)
    {
        var fields = json.Object("AuditLogDetailedRead");
        return new()
        {
            Action = fields.Optional("action", JsonInput.Text),
            Context = fields.OptionalValue("context", JsonInput.Any),
            Decision = fields.OptionalValue("decision", JsonInput.Boolean),
            EnvironmentId = fields.Required("env_id", JsonInput.Text),
            Id = fields.Required("id", JsonInput.Text),
            Input = fields.OptionalValue("input", JsonInput.Any),
            Objects = fields.Optional("objects", AuditLogObjects.ReadJson),
            OrganizationId = fields.Required("org_id", JsonInput.Text),
            PdpConfigId = fields.Optional("pdp_config_id", JsonInput.Text),
            ProjectId = fields.Required("project_id", JsonInput.Text),
            Query = fields.Optional("query", JsonInput.Text),
            RawData = fields.Required("raw_data", JsonInput.AnyObject),
            ResourceType = fields.Optional("resource_type", JsonInput.Text),
            Result = fields.OptionalValue("result", JsonInput.Any),
            Tenant = fields.Optional("tenant", JsonInput.Text),
            Timestamp = fields.Required("timestamp", JsonInput.Time),
            UserEmail = fields.Optional("user_email", JsonInput.Text),
            UserKey = fields.Optional("user_key", JsonInput.Text),
            UserName = fields.Optional("user_name", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("AuditLogDetailedRead")
            .Add("Action", Action)
            .Redact("Context", Context)
            .Add("Decision", Decision)
            .Add("EnvironmentId", EnvironmentId)
            .Add("Id", Id)
            .Redact("Input", Input)
            .Add("Objects", Objects)
            .Add("OrganizationId", OrganizationId)
            .Add("PdpConfigId", PdpConfigId)
            .Add("ProjectId", ProjectId)
            .Add("Query", Query)
            .Redact("RawData", RawData)
            .Add("ResourceType", ResourceType)
            .Redact("Result", Result)
            .Add("Tenant", Tenant)
            .Add("Timestamp", Timestamp)
            .Redact("UserEmail", UserEmail)
            .Add("UserKey", UserKey)
            .Redact("UserName", UserName)
            .ToString();
}
