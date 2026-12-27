using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>
/// Puts one schema in place of others that have the same fields, so that they share its class.
/// The rows of models.json with <c>same</c> name them.
/// </summary>
internal static class SharedModels
{
    /// <summary>
    /// Returns the spec without the schemas that share the class of another one.
    /// </summary>
    /// <param name="spec">The corrected spec of the API.</param>
    /// <param name="methods">The content of methods.json.</param>
    /// <param name="rules">The content of models.json.</param>
    public static JsonObject Apply(JsonObject spec, JsonObject methods, ModelRules rules)
    {
        var result = spec.DeepClone().AsObject();
        var schemas = Schemas.All(result);
        foreach (var (schema, row) in rules.Shared)
        {
            var of = JsonText.Member(row, "of")!;
            // The rules report a row that nothing uses.
            if (schemas[schema] is not JsonObject source || schemas[of] is not JsonObject target)
            {
                continue;
            }
            rules.Model(schema);
            var added = (row["adds"]?.AsArray() ?? [])
                .Select(field => field!.GetValue<string>())
                .ToHashSet();
            var different = Differences(source, target, added);
            if (different.Count > 0)
            {
                rules.Problem(
                    $"{schema} and {of} differ in [{string.Join(", ", different)}]. Give {schema} "
                        + "a class of its own in models.json, or correct its adds."
                );
                continue;
            }
            foreach (var field in added)
            {
                var definition = source["properties"]![field]!.DeepClone().AsObject();
                definition["description"] = OnlyReturnedBy(schema, spec, methods);
                // The default would hide that the call does not return the field.
                definition.Remove("default");
                target["properties"]![field] = definition;
            }
            Schemas.Redirect(result, schema, of);
        }
        return result;
    }

    /// <summary>
    /// Returns the fields that are not the same, apart from those that only the first one has.
    /// </summary>
    private static SortedSet<string> Differences(
        JsonObject first,
        JsonObject second,
        HashSet<string> added
    )
    {
        var left = FieldsOf(first);
        var right = FieldsOf(second);
        var different = new SortedSet<string>(
            left.Keys.Concat(right.Keys).Concat(added),
            StringComparer.Ordinal
        );
        different.RemoveWhere(name =>
            added.Contains(name)
                ? left.ContainsKey(name) && !right.ContainsKey(name)
                : JsonNode.DeepEquals(left.GetValueOrDefault(name), right.GetValueOrDefault(name))
        );
        if (!JsonNode.DeepEquals(first["enum"], second["enum"]))
        {
            different.Add("enum");
        }
        return different;
    }

    /// <summary>
    /// Returns what the class depends on: each field with its type, and whether it is required.
    /// </summary>
    private static Dictionary<string, JsonObject> FieldsOf(JsonObject schema)
    {
        var required = Schemas.Required(schema);
        var fields = new Dictionary<string, JsonObject>();
        foreach (var (name, definition) in Schemas.ShownProperties(schema))
        {
            var field = definition.DeepClone().AsObject();
            field.Remove("title");
            field.Remove("description");
            field["required"] = required.Contains(name);
            fields.Add(name, field);
        }
        return fields;
    }

    private static string OnlyReturnedBy(string schema, JsonObject spec, JsonObject methods)
    {
        var routes = Operation
            .Of(spec)
            .Where(operation =>
                Schemas.References(operation.Definition["responses"]).Contains(schema)
            )
            .Select(operation => operation.Route)
            .ToHashSet();
        string[] names =
        [
            .. JsonText
                .Objects(methods, "methods")
                .Where(row => routes.Contains(JsonText.Member(row, "route") ?? ""))
                .Select(row => $"`{TargetMethods.CallOf(row)}`")
                .Order(StringComparer.Ordinal),
        ];
        return names.Length == 1
            ? $"Only {names[0]} returns it."
            : $"Only {string.Join(", ", names[..^1])} and {names[^1]} return it.";
    }
}
