using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>
/// The code for the questions to the PDP and for its answers is written by hand. These tests
/// compare its names and types with the pinned specs of both PDPs.
/// </summary>
public class DecisionSpecTests
{
    private static readonly Dictionary<string, object?> Values = new() { ["note"] = "x" };

    private static readonly User User = new("ada")
    {
        Email = "ada@example.com",
        FirstName = "Ada",
        LastName = "L",
        Attributes = Values,
    };

    private static readonly Resource Resource = new("document")
    {
        Key = "a",
        Tenant = "acme",
        Attributes = Values,
        Context = Values,
    };

    private static readonly CheckRequest Check = new(User, "read", Resource) { Context = Values };

    private static readonly AuthZenSubject Subject = new("user", "ada") { Properties = Values };

    private static readonly AuthZenResource Found = new("document")
    {
        Id = "a",
        Tenant = "acme",
        Properties = Values,
    };

    private static readonly AuthZenEvaluation Evaluation = new(Subject, "read", Found)
    {
        Context = Values,
    };

    /// <summary>A call with everything set for each route of the PDP, by its path.</summary>
    private static readonly Dictionary<string, Func<Permit, Task<object?>>> Calls = new()
    {
        ["/allowed"] = async permit =>
            await permit.CheckAsync(User, "read", Resource, Values, Stop),
        ["/allowed/bulk"] = async permit => await permit.BulkCheckAsync([Check], Values, Stop),
        ["/allowed/all-tenants"] = async permit =>
            await permit.CheckInAllTenantsAsync(User, "read", Resource, Values, Stop),
        ["/allowed_url"] = async permit =>
            await permit.CheckUrlAsync(User, "GET", "https://example.com", "acme", Values, Stop),
        ["/authorized_users"] = async permit =>
            await permit.GetAuthorizedUsersAsync("read", Resource, Values, Stop),
        ["/user-permissions"] = async permit =>
            await permit.GetUserPermissionsAsync(
                new UserPermissionsQuery(User)
                {
                    Tenants = ["acme"],
                    Resources = ["document:a"],
                    ResourceTypes = ["document"],
                    Context = Values,
                },
                Stop
            ),
        ["/user-tenants"] = async permit => await permit.GetUserTenantsAsync(User, Values, Stop),
        ["/local/role_assignments"] = async permit =>
            (await permit.ListLocalRoleAssignmentsAsync(null, Stop)).Items,
        ["/.well-known/authzen-configuration"] = async permit =>
            await permit.AuthZen.GetMetadataAsync(Stop),
        ["/access/v1/evaluation"] = async permit =>
            await permit.AuthZen.EvaluateAsync(Evaluation, Stop),
        ["/access/v1/evaluations"] = async permit =>
            await permit.AuthZen.BulkEvaluateAsync([Evaluation], Stop),
        ["/access/v1/search/subject"] = async permit =>
            await permit.AuthZen.SearchSubjectsAsync("user", "read", Found, Values, Stop),
        ["/access/v1/search/resource"] = async permit =>
            await permit.AuthZen.SearchResourcesAsync(Subject, "read", "document", Values, Stop),
        ["/access/v1/search/action"] = async permit =>
            await permit.AuthZen.SearchActionsAsync(Subject, Found, Values, Stop),
    };

    private static readonly Dictionary<string, JsonObject> Specs = new[]
    {
        "pdp-container",
        "pdp-cloud",
    }.ToDictionary(
        name => name,
        name =>
            JsonNode
                .Parse(File.ReadAllText(Repository.PathOf($"api-specs/{name}.json")))!
                .AsObject()
    );

    /// <summary>
    /// What the client sends although a spec does not have it. The container reads the names of a
    /// user, which its spec writes in another way. Only its spec has the context of a resource.
    /// </summary>
    private static readonly string[] Unlisted =
    [
        "pdp-container: User.first_name",
        "pdp-container: User.last_name",
        "pdp-cloud: Resource.context",
    ];

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public void Each_route_of_the_pdp_has_a_call_here() =>
        Assert.Equal(
            RouteTests
                .Sent.Values.Where(route => route.Target == Target.Pdp && !route.IsDoneByApi)
                .Select(route => route.Template)
                .Order(StringComparer.Ordinal),
            Calls.Keys.Order(StringComparer.Ordinal)
        );

    [Fact]
    public async Task The_questions_have_the_names_of_the_specs()
    {
        var differences = new List<string>();
        foreach (var (name, spec, path, operation) in Operations())
        {
            if (operation["requestBody"] is not { } body)
            {
                continue;
            }
            var (requests, _) = await AskAsync(path, operation, spec);
            differences.AddRange(
                requests
                    .SelectMany(sent => Differences(sent, SchemaOf(body), spec, path))
                    .Select(difference => $"{name}: {difference}")
            );
        }
        Assert.Equal(
            Unlisted.Order(StringComparer.Ordinal),
            differences.Distinct().Order(StringComparer.Ordinal)
        );
    }

    [Fact]
    public async Task The_answers_are_read_by_the_names_of_the_specs()
    {
        var empty = new List<string>();
        foreach (var (name, spec, path, operation) in Operations())
        {
            var (_, answer) = await AskAsync(path, operation, spec);
            empty.AddRange(Empty(answer, path).Select(place => $"{name}: {place}"));
        }
        // The client keeps the tenant of a question, and an answer has none.
        Assert.Equal(["pdp-cloud: AuthZenResource.Tenant"], empty.Distinct());
    }

    private static IEnumerable<(string, JsonObject, string, JsonObject)> Operations() =>
        from spec in Specs
        from path in Calls.Keys
        where spec.Value["paths"]!.AsObject().ContainsKey(path)
        let methods = spec.Value["paths"]![path]!.AsObject()
        select (spec.Key, spec.Value, path, methods.Single().Value!.AsObject());

    /// <summary>Asks a server whose answer has every field of the spec.</summary>
    private static async Task<(IEnumerable<JsonNode> Requests, object? Answer)> AskAsync(
        string path,
        JsonObject operation,
        JsonObject spec
    )
    {
        var answer = Example(SchemaOf(operation["responses"]!["200"]!), spec);
        var isSearch = answer is JsonObject fields && fields.ContainsKey("page");
        var first = RawServer.Status(200, answer.ToJsonString());
        if (isSearch)
        {
            answer["page"] = null;
        }
        using var server = new RawServer(first, RawServer.Status(200, answer.ToJsonString()));
        using var permit = PermitTests.Calls.ClientOf(server);
        var result = await Calls[path](permit);
        Assert.Equal(isSearch ? 2 : 1, server.Requests.Count);
        return (
            server
                .Requests.Where(sent => sent.Body.Length > 0)
                .Select(sent => JsonNode.Parse(sent.Body)!),
            result
        );
    }

    private static JsonObject SchemaOf(JsonNode body) =>
        body["content"]!["application/json"]!["schema"]!.AsObject();

    /// <summary>Returns the forms that a value can have, without null, and their name.</summary>
    private static IEnumerable<(string Name, JsonObject Schema)> FormsOf(
        JsonObject schema,
        JsonObject spec,
        string name
    )
    {
        if ((string?)schema["$ref"] is { } reference)
        {
            name = reference.Split('/')[^1];
            return FormsOf(spec["components"]!["schemas"]![name]!.AsObject(), spec, name);
        }
        return (schema["anyOf"] ?? schema["oneOf"]) is JsonArray forms
                ? forms.SelectMany(form => FormsOf(form!.AsObject(), spec, name))
            : TypesOf(schema) is ["null"] ? []
            : [(name, schema)];
    }

    private static string[] TypesOf(JsonObject schema) =>
        schema["type"] is JsonArray types ? [.. types.Select(type => (string)type!)]
        : schema["type"] is { } type ? [(string)type!]
        : [];

    /// <summary>Returns a value of the first form with every field set.</summary>
    private static JsonNode Example(JsonObject schema, JsonObject spec)
    {
        var form = FormsOf(schema, spec, "").First().Schema;
        if (form["properties"] is JsonObject properties)
        {
            return new JsonObject(
                properties.Select(field =>
                    KeyValuePair.Create(
                        field.Key,
                        (JsonNode?)Example(field.Value!.AsObject(), spec)
                    )
                )
            );
        }
        return TypesOf(form).FirstOrDefault(type => type != "null") switch
        {
            "array" => new JsonArray(Example(form["items"]!.AsObject(), spec)),
            "object" => new JsonObject
            {
                ["x"] = form["additionalProperties"] is JsonObject { Count: > 0 } values
                    ? Example(values, spec)
                    : "x",
            },
            "boolean" => JsonValue.Create(true),
            "string" => JsonValue.Create("x"),
            var type => throw new InvalidDataException($"No example for the type {type}."),
        };
    }

    /// <summary>Returns the places in which a sent value is not as in the spec.</summary>
    private static List<string> Differences(
        JsonNode? sent,
        JsonObject schema,
        JsonObject spec,
        string place
    ) =>
        FormsOf(schema, spec, place)
            .Select(form => DifferencesFrom(sent, form.Schema, spec, form.Name).ToList())
            .MinBy(found => found.Count)!;

    private static IEnumerable<string> DifferencesFrom(
        JsonNode? sent,
        JsonObject schema,
        JsonObject spec,
        string place
    )
    {
        var type = sent?.GetValueKind() switch
        {
            JsonValueKind.Object => "object",
            JsonValueKind.Array => "array",
            JsonValueKind.String => "string",
            _ => throw new InvalidDataException($"{place} is {sent?.ToJsonString() ?? "null"}."),
        };
        if (!TypesOf(schema).Contains(type))
        {
            return [$"{place} is of the type {type}"];
        }
        if (sent is JsonArray items)
        {
            var schemaOfItem = schema["items"]!.AsObject();
            return items.SelectMany(item => Differences(item, schemaOfItem, spec, place));
        }
        if (sent is not JsonObject fields || schema["properties"] is not JsonObject properties)
        {
            return [];
        }
        var required = schema["required"]?.AsArray().Select(name => (string)name!) ?? [];
        return
        [
            .. required
                .Where(name => !fields.ContainsKey(name))
                .Select(name => $"no {place}.{name}"),
            .. fields.SelectMany(field =>
                properties[field.Key] is JsonObject known
                    ? Differences(field.Value, known, spec, $"{place}.{field.Key}")
                    : [$"{place}.{field.Key}"]
            ),
        ];
    }

    /// <summary>Returns the places in which an answer has no value.</summary>
    private static IEnumerable<string> Empty(object? value, string place) =>
        value switch
        {
            null or false or "" => [place],
            string or true or JsonElement => [],
            IDictionary values => EmptyItems(values.Values, place),
            IEnumerable items => EmptyItems(items, place),
            _ => value
                .GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .SelectMany(property =>
                    Empty(property.GetValue(value), $"{value.GetType().Name}.{property.Name}")
                ),
        };

    private static IEnumerable<string> EmptyItems(IEnumerable items, string place)
    {
        var all = items.Cast<object?>().ToList();
        return all.Count == 0 ? [place] : all.SelectMany(item => Empty(item, place));
    }
}
