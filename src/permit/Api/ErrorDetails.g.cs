// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK.Api;

/// <summary>
/// A part of <see cref="TaskResultEnvironmentRead"/> or
/// <see cref="TaskResultPolicyGuardScopeRead"/>.
/// </summary>
public sealed record ErrorDetails
{
    /// <summary>The additional info.</summary>
    public JsonElement? AdditionalInfo { get; init; }

    /// <summary>The error code.</summary>
    public ApiErrorCode ErrorCode { get; init; }

    /// <summary>The ID.</summary>
    public string Id { get; init; } = "";

    /// <summary>The message.</summary>
    public string Message { get; init; } = "";

    /// <summary>The support link.</summary>
    public string? SupportLink { get; init; }

    /// <summary>The title.</summary>
    public string Title { get; init; } = "";

    internal static ErrorDetails ReadJson(JsonInput json)
    {
        var fields = json.Object("ErrorDetails");
        return new()
        {
            AdditionalInfo = fields.OptionalValue("additional_info", JsonInput.Any),
            ErrorCode = fields.Required("error_code", ApiErrorCode.ReadJson),
            Id = fields.Required("id", JsonInput.Text),
            Message = fields.Optional("message", JsonInput.Text) ?? "",
            SupportLink = fields.Optional("support_link", JsonInput.Text),
            Title = fields.Required("title", JsonInput.Text),
        };
    }

    /// <summary>
    /// Returns the values for a log. Credentials, settings, values of attributes, and names and
    /// email addresses of people show as [REDACTED].
    /// </summary>
    public override string ToString() =>
        new ModelText("ErrorDetails")
            .Redact("AdditionalInfo", AdditionalInfo)
            .Add("ErrorCode", ErrorCode)
            .Add("Id", Id)
            .Add("Message", Message)
            .Add("SupportLink", SupportLink)
            .Add("Title", Title)
            .ToString();
}
