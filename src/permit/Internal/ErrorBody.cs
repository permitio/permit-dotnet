using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>What an error reply says, as the server wrote it. Clean each text before use.</summary>
/// <param name="Id">The ID of the request.</param>
/// <param name="Title">A short title.</param>
/// <param name="Code">The error code, such as <c>NOT_FOUND</c>.</param>
/// <param name="Message">What went wrong.</param>
/// <param name="Errors">The fields that failed, or the reports on a condition set.</param>
/// <param name="AdditionalInfo">Details of some errors.</param>
internal sealed record ErrorBody(
    string? Id,
    string? Title,
    string? Code,
    string? Message,
    IReadOnlyList<PermitFieldError> Errors,
    JsonElement? AdditionalInfo
)
{
    private static readonly ErrorBody Empty = new(null, null, null, null, [], null);

    private static readonly JsonDocumentOptions Options = new() { MaxDepth = 256 };

    /// <summary>
    /// Reads the body of an error reply. A body that is not a JSON object, such as an HTML page of
    /// a proxy, gives an empty result. So does a known field of another type.
    /// </summary>
    public static ErrorBody Parse(ReadOnlySpan<byte> body)
    {
        JsonElement root;
        try
        {
            root = JsonElement.Parse(body, Options);
        }
        catch (JsonException)
        {
            // The status alone still says what failed.
            return Empty;
        }
        if (root.ValueKind != JsonValueKind.Object)
        {
            return Empty;
        }
        var members = MembersOf(root);
        var detail = members.GetValueOrDefault("detail");
        var info = members.GetValueOrDefault("additional_info");
        var errors = ErrorsIn(detail);
        return new ErrorBody(
            Text(members.GetValueOrDefault("id")),
            Text(members.GetValueOrDefault("title")),
            Text(members.GetValueOrDefault("error_code")),
            Text(members.GetValueOrDefault("message")) ?? Text(detail) ?? InnerText(detail),
            errors.Count > 0 ? errors : ErrorsIn(info),
            info.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null ? null : info
        );
    }

    /// <summary>Returns a text, or null for another type and for invalid Unicode.</summary>
    public static string? Text(JsonElement value)
    {
        try
        {
            return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Returns the name of a member, or null for invalid Unicode.</summary>
    public static string? NameOf(JsonProperty member)
    {
        try
        {
            return member.Name;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Returns the members of an object, and none for another type.</summary>
    private static Dictionary<string, JsonElement> MembersOf(JsonElement value)
    {
        var members = new Dictionary<string, JsonElement>();
        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (var member in value.EnumerateObject())
            {
                if (NameOf(member) is { } name)
                {
                    members[name] = member.Value;
                }
            }
        }
        return members;
    }

    /// <summary>Reads a detail such as <c>{"error": "why"}</c>.</summary>
    private static string? InnerText(JsonElement detail)
    {
        // The other members can repeat a credential that the caller sent, such as "token".
        var members = MembersOf(detail);
        return Text(members.GetValueOrDefault("error"))
            ?? Text(members.GetValueOrDefault("errors"));
    }

    /// <summary>
    /// Reads a list of errors, or one inside an object, such as <c>{"reports": [...]}</c> or
    /// <c>{"errors": {"error-0": {...}}}</c>.
    /// </summary>
    private static List<PermitFieldError> ErrorsIn(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var members = MembersOf(value);
            value = members.GetValueOrDefault("errors", members.GetValueOrDefault("reports"));
        }
        var items = value.ValueKind switch
        {
            JsonValueKind.Array => value.EnumerateArray(),
            JsonValueKind.Object => MembersOf(value)
                .Where(member => member.Key.StartsWith("error-", StringComparison.Ordinal))
                .Select(member => member.Value),
            _ => [],
        };
        return [.. items.Select(ErrorIn).OfType<PermitFieldError>()];
    }

    private static PermitFieldError? ErrorIn(JsonElement item)
    {
        // "input" repeats what the caller sent, which can be a credential.
        var members = MembersOf(item);
        var message = Text(members.GetValueOrDefault("msg"))
            ?? Text(members.GetValueOrDefault("message"));
        if (message is null)
        {
            return null;
        }
        var location = LocationIn(members.GetValueOrDefault("loc"))
            ?? LocationIn(members.GetValueOrDefault("location"))
            ?? Text(members.GetValueOrDefault("reference"))
            ?? "";
        return new PermitFieldError(location, message)
        {
            Type = Text(members.GetValueOrDefault("type"))
                ?? Text(members.GetValueOrDefault("code")),
        };
    }

    /// <summary>Joins a location such as <c>["body", 0, "email"]</c>.</summary>
    private static string? LocationIn(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Array)
        {
            return null;
        }
        var parts = value
            .EnumerateArray()
            .Select(part =>
                part.ValueKind == JsonValueKind.Number ? part.GetRawText() : Text(part)
            );
        return string.Join('.', parts.Where(part => part is not null));
    }
}
