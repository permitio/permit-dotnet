using System.Globalization;
using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>
/// What a caller of an operation relies on: the form of its reply and what it must send.
/// </summary>
internal sealed class Contract
{
    private const string None = "none";
    private const string One = "one";
    private const string List = "list";
    private const string Page = "page";
    private const string Json = "application/json";

    private readonly SortedSet<string> replies = new(StringComparer.Ordinal);
    private readonly SortedSet<string> required = new(StringComparer.Ordinal);
    private readonly SortedSet<string> parameters = new(StringComparer.Ordinal);
    private readonly SortedSet<string> sends = new(StringComparer.Ordinal);
    private readonly SortedSet<string> returns = new(StringComparer.Ordinal);
    private int? pageLimit;

    /// <summary>
    /// None, one, list or page, or null where the specs leave it open.
    /// </summary>
    /// <remarks>
    /// It is none when any successful reply has no body, because a caller cannot count on one. It
    /// is page for a list or a page, because the client reads both in the same way. Any other mix
    /// is no form that a row can have, so the text names its parts.
    /// </remarks>
    public string? Reply
    {
        get
        {
            if (replies.Contains(None))
            {
                return None;
            }
            if (replies.SetEquals([List, Page]))
            {
                return Page;
            }
            return replies.Count == 0 ? null : string.Join(" or ", replies);
        }
    }

    /// <summary>The required parameters outside the path, or null if there are none.</summary>
    public string? Requires => Text(required, ", ");

    /// <summary>
    /// Every parameter outside the path with the form of its value, or null if there are none.
    /// </summary>
    public string? Parameters => Text(parameters, ", ");

    /// <summary>The form of the request body, or null if there is none.</summary>
    public string? Sends => Text(sends, " or ");

    /// <summary>The form of the body of a successful reply, or null if there is none.</summary>
    public string? Returns => Text(returns, " or ");

    /// <summary>
    /// The largest page that a caller can ask for, or null if there are no pages.
    /// </summary>
    public string? PageLimit => pageLimit?.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Adds what one spec says about the operation. Both PDPs can serve the same one.
    /// </summary>
    public void Add(JsonObject definition, JsonObject spec)
    {
        AddBody(sends, definition["requestBody"]);
        if (definition["responses"] is JsonObject responses)
        {
            foreach (var (status, reply) in responses)
            {
                if (status.StartsWith('2'))
                {
                    AddReply(reply!["content"]?.AsObject(), spec);
                    AddBody(returns, reply);
                }
            }
        }
        if (definition["parameters"] is JsonArray items)
        {
            foreach (var parameter in items.Select(item => item!.AsObject()))
            {
                var place = JsonText.Member(parameter, "in");
                var name = JsonText.Member(parameter, "name");
                // The route shows the parameters of the path.
                if (place != "path")
                {
                    parameters.Add($"{place} {name}: {FormOf(parameter["schema"])}");
                    if (JsonText.Member(parameter, "required") == "true")
                    {
                        required.Add($"{place} {name}");
                    }
                }
                if (name == "per_page")
                {
                    var limit = MaximumOf(parameter);
                    pageLimit = Math.Min(pageLimit ?? limit, limit);
                }
            }
        }
    }

    private static string? Text(SortedSet<string> parts, string separator) =>
        parts.Count == 0 ? null : string.Join(separator, parts);

    private static string FormOf(JsonNode? schema) => Schemas.Form(schema?.AsObject() ?? []);

    private static void AddBody(SortedSet<string> forms, JsonNode? body)
    {
        foreach (var (type, content) in body?["content"]?.AsObject() ?? [])
        {
            var form = FormOf(content!["schema"]);
            forms.Add(type == Json ? form : $"{type} {form}");
        }
    }

    private static int MaximumOf(JsonObject parameter) =>
        parameter["schema"]?["maximum"] is JsonValue maximum
            ? (int)maximum.GetValue<double>()
            : throw new InvalidDataException("The spec gives no maximum for per_page.");

    private void AddReply(JsonObject? content, JsonObject spec)
    {
        if (content is null)
        {
            replies.Add(None);
        }
        else if (content[Json] is { } json)
        {
            AddForm(json["schema"]!.AsObject(), spec);
        }
        else
        {
            replies.UnionWith(content.Select(form => form.Key));
        }
    }

    private void AddForm(JsonObject schema, JsonObject spec)
    {
        if (schema["anyOf"] is JsonArray forms)
        {
            foreach (var form in forms)
            {
                AddForm(form!.AsObject(), spec);
            }
        }
        else if (schema.ContainsKey("$ref"))
        {
            foreach (var name in Schemas.References(schema))
            {
                AddForm(Schemas.All(spec)[name]!.AsObject(), spec);
            }
        }
        else if (!Schemas.IsAny(schema))
        {
            replies.Add(KindOf(schema));
        }
    }

    private static string KindOf(JsonObject schema)
    {
        var type = JsonText.Member(schema, "type");
        if (type == "array")
        {
            return List;
        }
        if (type == "null")
        {
            return type;
        }
        return
            schema["properties"] is JsonObject properties
            && properties.ContainsKey("data")
            && properties.ContainsKey("total_count")
            && properties.ContainsKey("page_count")
            ? Page
            : One;
    }
}
