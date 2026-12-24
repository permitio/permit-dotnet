using System.Text.Json;
using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>
/// Decides which types to generate from the corrected spec, and what is in each. It follows only
/// the fields that the models show, from the operations that the SDK covers.
/// </summary>
internal sealed class ModelPlan
{
    private const string JsonContent = "application/json";
    private const string EarlyAccess = "early-access";

    private const string EarlyAccessText =
        "Early access: the API may change, and this type with it, also in a minor release.";

    /// <summary>What a schema with fixed fields does not have.</summary>
    private static readonly string[] OpenForms = ["patternProperties", "anyOf", "oneOf", "allOf"];

    private readonly JsonObject schemas;
    private readonly ModelRules rules;
    private readonly HashSet<string> clearable;
    private readonly SortedDictionary<string, Use> uses = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, Model> fieldEnums = new(StringComparer.Ordinal);
    private readonly HashSet<string> requestRoots = [];
    private readonly HashSet<string> replyRoots = [];
    private readonly List<Model> models = [];
    private readonly List<ListBody> listBodies = [];

    private ModelPlan(JsonObject schemas, ModelRules rules, HashSet<string> clearable)
    {
        this.schemas = schemas;
        this.rules = rules;
        this.clearable = clearable;
    }

    public IReadOnlyList<Model> Models => models;

    /// <summary>The request bodies that hold only a list, and have no type.</summary>
    public IReadOnlyList<ListBody> ListBodies => listBodies;

    /// <summary>Plans the types. Read them only if the rules then have no problem.</summary>
    /// <param name="spec">The corrected spec of the API.</param>
    /// <param name="files">The other files of api-specs.</param>
    /// <param name="rules">The content of models.json.</param>
    public static ModelPlan Of(JsonObject spec, DecisionFiles files, ModelRules rules)
    {
        var shared = SharedModels.Apply(spec, files.Methods, rules);
        var clearable = JsonText
            .Objects(files.Behaviour, "nulls")
            .Where(row => JsonText.Member(row, "null") == "clears")
            .Select(row => JsonText.Member(row, "field")!)
            .ToHashSet();
        var plan = new ModelPlan(Schemas.All(shared), rules, clearable);
        plan.FindUses(shared, files.Registry);
        foreach (var (schema, use) in plan.uses)
        {
            if (rules.Model(schema) is { } rule)
            {
                rules.CheckForms(schema, plan.schemas[schema]!.AsObject());
                plan.Add(schema, rule, use);
            }
        }
        plan.models.AddRange(plan.fieldEnums.Values);
        foreach (var model in plan.models)
        {
            plan.CheckNames(model);
        }
        return plan;
    }

    /// <summary>
    /// Returns a JSON object with every field of a type, for the tests of the models.
    /// </summary>
    public JsonObject SampleOf(Model model) => Sample(SchemaOf(model.Name));

    private string SchemaOf(string name) => uses.Keys.First(key => rules.ClassOf(key) == name);

    private void FindUses(JsonObject spec, JsonObject registry)
    {
        var covered = OperationRegistry.CoveredApiRows(registry);
        foreach (var operation in Operation.Of(spec))
        {
            if (!covered.TryGetValue(operation.Route, out var row))
            {
                continue;
            }
            var isReleased = operation.Stage != EarlyAccess;
            var isCreate = operation.Route.StartsWith("POST ", StringComparison.Ordinal);
            var method = TargetMethods.CallOf(row);
            foreach (var root in QueryRoots(operation.Definition))
            {
                Visit(root, isRequest: true, isReleased, []);
                AddCall(uses[root].Queries, method);
            }
            foreach (var root in Roots(operation.Definition["requestBody"]))
            {
                requestRoots.Add(root);
                Visit(root, isRequest: true, isReleased, [], isCreate);
                foreach (var schema in WithItems(root, "list"))
                {
                    AddCall(uses[schema].Sends, method);
                }
            }
            foreach (var (status, reply) in operation.Definition["responses"]!.AsObject())
            {
                foreach (var root in status.StartsWith('2') ? Roots(reply) : [])
                {
                    replyRoots.Add(root);
                    Visit(root, isRequest: false, isReleased, []);
                    foreach (var schema in WithItems(root, "client"))
                    {
                        AddCall(uses[schema].Returns, method);
                    }
                }
            }
        }
    }

    private static void AddCall(SortedSet<string> calls, string? method)
    {
        if (method is not null)
        {
            calls.Add(method);
        }
    }

    /// <summary>
    /// Returns a schema, and those that it holds too if callers do not see it itself.
    /// </summary>
    private IEnumerable<string> WithItems(string root, string kind) =>
        rules.NotClass(root) == kind
            ? Schemas.References(ObjectOf(Shown(root))).Where(uses.ContainsKey).Prepend(root)
            : [root];

    /// <summary>
    /// Returns the schemas that the query parameters of an operation are, or are a list of.
    /// </summary>
    private static SortedSet<string> QueryRoots(JsonObject definition) =>
        Schemas.References(
            new JsonArray([
                .. (definition["parameters"]?.AsArray() ?? [])
                    .Select(parameter => parameter!.AsObject())
                    .Where(parameter => JsonText.Member(parameter, "in") == "query")
                    .Select(parameter => parameter["schema"]?.DeepClone()),
            ])
        );

    /// <summary>
    /// Returns the schemas that a body is, or is a list or a page of.
    /// </summary>
    private SortedSet<string> Roots(JsonNode? body)
    {
        var schema = body?["content"]?[JsonContent]?["schema"];
        return WithoutPages(Schemas.References(schema));
    }

    private SortedSet<string> WithoutPages(IEnumerable<string> names) =>
        new(
            names.SelectMany(name =>
                rules.NotClass(name) == "page" ? Schemas.References(PageItems(name)) : [name]
            ),
            StringComparer.Ordinal
        );

    private JsonNode? PageItems(string name)
    {
        var forms = ShownForms(name);
        var isPage =
            forms.Remove("data", out var items)
            && items.StartsWith('[')
            // Only some pages have it. It repeats the total, up to a limit.
            && (!forms.Remove("pagination_count", out var count) || count == "integer")
            && forms.Count == 2
            && forms.GetValueOrDefault("page_count") == "integer"
            && forms.GetValueOrDefault("total_count") == "integer";
        if (isPage)
        {
            return schemas[name]!["properties"]!["data"];
        }
        rules.Problem(
            $"{name} is not a list with its counts any more: {Text(ShownForms(name))}. Change the "
                + "client's reader of pages, then the generator."
        );
        return null;
    }

    private SortedDictionary<string, string> ShownForms(string schema) =>
        new(
            Shown(schema).ToDictionary(field => field.Key, field => Schemas.Form(field.Value)),
            StringComparer.Ordinal
        );

    private static string Text(IEnumerable<KeyValuePair<string, string>> forms) =>
        string.Join(", ", forms.Select(field => $"{field.Key}: {field.Value}"));

    private void Visit(
        string name,
        bool isRequest,
        bool isReleased,
        HashSet<string> seen,
        bool isCreate = false
    )
    {
        if (!seen.Add(name))
        {
            return;
        }
        if (!uses.TryGetValue(name, out var use))
        {
            use = new Use();
            uses.Add(name, use);
        }
        use.IsRequest |= isRequest;
        use.IsReply |= !isRequest;
        use.IsReleased |= isReleased;
        use.IsCreate |= isCreate;
        foreach (var (field, definition) in Shown(name))
        {
            if (rules.Kind($"{name}.{field}") == "object")
            {
                continue;
            }
            foreach (var child in WithoutPages(Schemas.References(definition)))
            {
                Visit(child, isRequest, isReleased, seen, isCreate);
                uses[child].Parents.Add(name);
            }
        }
    }

    /// <summary>
    /// Returns the fields that the API documents and models.json does not leave out.
    /// </summary>
    private Dictionary<string, JsonObject> Shown(string schema) =>
        Schemas
            .ShownProperties(schemas[schema]!.AsObject())
            .Where(field => rules.Kind($"{schema}.{field.Name}") != "omitted")
            .ToDictionary(field => field.Name, field => field.Definition);

    private static JsonObject ObjectOf(Dictionary<string, JsonObject> fields) =>
        new(
            fields.Select(field =>
                KeyValuePair.Create(field.Key, (JsonNode?)field.Value.DeepClone())
            )
        );

    private void Add(string schema, JsonObject rule, Use use)
    {
        var definition = schemas[schema]!.AsObject();
        if (!definition.ContainsKey("enum") && !HasFixedFields(definition))
        {
            rules.Problem(
                $"{schema} is not an object with fixed fields: {definition.ToJsonString()}"
            );
            return;
        }
        if (JsonText.Member(rule, "class") is not { } name)
        {
            CheckWithoutClass(schema, rule, definition, use);
            return;
        }
        List<string> description = [WhereUsed(use)];
        if (definition.ContainsKey("enum"))
        {
            models.Add(Enumeration(name, schema, definition, description, !use.IsReleased));
            return;
        }
        var required = Schemas.Required(definition);
        var shown = Shown(schema);
        var missing = required.Except(shown.Keys).Order(StringComparer.Ordinal).ToList();
        if (use.IsRequest && missing.Count > 0)
        {
            rules.Problem(
                $"{schema} requires [{string.Join(", ", missing)}], which the model does not have."
            );
        }
        description.AddRange(DocText.Paragraphs(rules.Note(schema)));
        models.Add(
            new Model
            {
                Name = name,
                Description = WithStage(description, !use.IsReleased),
                IsEarlyAccess = !use.IsReleased,
                IsRequest = use.IsRequest,
                IsReply = use.IsReply,
                Fields =
                [
                    .. shown.Select(field =>
                        Field(schema, field.Key, field.Value, required.Contains(field.Key), use)
                    ),
                ],
            }
        );
    }

    /// <summary>
    /// Adds a problem for each member whose name C# does not allow, or that another member has.
    /// </summary>
    private void CheckNames(Model model)
    {
        var names = model.Values is { } values
            ? values.Select(ModelWriter.ConstantOf).Append("Value")
            : model.Fields.SelectMany(field =>
                field.HasClear ? [field.Name, $"Clear{field.Name}"] : new[] { field.Name }
            );
        foreach (var name in names.Append(model.Name).CountBy(name => name))
        {
            if (name.Value > 1 || !char.IsAsciiLetterUpper(name.Key.FirstOrDefault()))
            {
                rules.Problem(
                    $"{model.Name} cannot have a member with the name {name.Key}. Give the field "
                        + "another name in models.json, or change the names of the generator."
                );
            }
        }
    }

    private static bool HasFixedFields(JsonObject definition) =>
        JsonText.Member(definition, "type") == "object"
        && JsonText.Member(definition, "additionalProperties") is null or "false"
        && !OpenForms.Any(definition.ContainsKey);

    private void CheckWithoutClass(string schema, JsonObject rule, JsonObject definition, Use use)
    {
        switch (JsonText.Member(rule, "as"))
        {
            case "empty" when Schemas.ShownProperties(definition).Any():
                rules.Problem($"{schema} has fields now. Give it a class in models.json.");
                break;
            case "omitted" when requestRoots.Contains(schema) || replyRoots.Contains(schema):
                rules.Problem($"{schema} is omitted, and a request or a reply holds it.");
                break;
            case "list":
                AddListBody(schema, definition, use);
                break;
            case "client":
                CheckClientFields(schema, rule);
                break;
        }
    }

    private void AddListBody(string schema, JsonObject definition, Use use)
    {
        var shown = Shown(schema);
        if (
            shown.Count != 1
            || JsonText.Member(shown.Values.First(), "type") != "array"
            || !Schemas.Required(definition).Contains(shown.Keys.First())
            || use.IsReply
            || !requestRoots.Contains(schema)
        )
        {
            rules.Problem($"{schema} is not a request body with one list that it needs.");
            return;
        }
        var (json, list) = shown.First();
        var path = $"{schema}.{json}";
        rules.CheckSensitive(path, json, list);
        listBodies.Add(new ListBody(schema, json, TypeOf(path, list, use)));
    }

    /// <summary>
    /// The client writes or reads such a schema by hand, so it must hear of a change.
    /// </summary>
    private void CheckClientFields(string schema, JsonObject rule)
    {
        var expected = rule["fields"]!
            .AsObject()
            .Select(field => KeyValuePair.Create(field.Key, field.Value!.GetValue<string>()))
            .OrderBy(field => field.Key, StringComparer.Ordinal);
        var found = ShownForms(schema);
        if (!found.SequenceEqual(expected))
        {
            rules.Problem(
                $"{schema} has other fields now: {Text(found)}. Change the code of the client that "
                    + "handles it, then models.json."
            );
        }
    }

    private ModelField Field(
        string schema,
        string json,
        JsonObject definition,
        bool isRequired,
        Use use
    )
    {
        var path = $"{schema}.{json}";
        if (!IsBoolean(definition))
        {
            rules.CheckSensitive(path, json, definition);
        }
        rules.CheckDeprecated(path, definition);
        var isAny = Schemas.IsAny(definition);
        var type = isAny ? ModelType.Any : TypeOf(path, definition, use);
        if (use.IsRequest && isAny)
        {
            rules.Problem($"{path} can be anything, also in a request.");
        }
        else if (use.IsRequest && type.Writer is null)
        {
            rules.Problem($"{path} is a time in a request, which the SDK does not write yet.");
        }
        var isRedacted = IsRedacted(path, json, definition);
        // Any other row of the field itself has decided about its content.
        if (rules.Kind(path) is null or "object" && type.HasAnyContent)
        {
            isRedacted |= rules.RedactsAnyContent(path, json);
        }
        var name = rules.NameOf(path, json);
        var isNullable = isAny || Schemas.IsNullable(definition);
        var description = JsonText.Member(definition, "description") ?? "";
        var isClearable = rules.HasClear(path, use.IsRequest && clearable.Contains(path));
        return new ModelField
        {
            Json = json,
            Name = name,
            Type = type,
            Description =
            [
                .. DocText.Paragraphs(rules.Note(path)),
                .. DocText.Paragraphs(rules.Spell(description)),
            ],
            IsRequired = isRequired,
            IsNullable = isNullable,
            NullText =
                !isNullable || !isRequired || !use.IsRequest ? null
                : isClearable && !use.IsCreate ? "Null removes the value."
                : "Null stands for no value.",
            ClearText = isClearable && !isRequired ? ClearText(schema, name, definition, use) : [],
            Fallback = isAny || !use.IsReply ? null : FallbackOf(path, definition, type),
            IsRedacted = isRedacted,
        };
    }

    /// <summary>
    /// Returns the documentation of the property that clears a field. Only where nothing but an
    /// update sends the field, null leaves a value as it is. With a default, the API can also set
    /// that, so a note has to say it.
    /// </summary>
    private List<string> ClearText(string schema, string field, JsonObject definition, Use use)
    {
        var path = $"{schema}.Clear{field}";
        if (rules.Note(path) is { Length: > 0 } note)
        {
            return [.. DocText.Paragraphs(note)];
        }
        if (definition["default"] is { } value and not JsonObject { Count: 0 })
        {
            rules.Problem(
                $"{path} is for a field with the default {value.ToJsonString()}. Give it a note in "
                    + "models.json that says what the API does when the field is left out."
            );
        }
        var removes = $"Removes the {DocText.WordsOf(field)}.";
        return
        [
            use.IsCreate
                ? removes
                : $"{removes} A null {DocText.Link(field)} alone changes nothing.",
        ];
    }

    private bool IsRedacted(string path, string json, JsonObject definition) =>
        rules.Kind(path) == "redacted"
        || (!IsBoolean(definition) && rules.RedactsPersonalData(path, json));

    /// <summary>
    /// Returns the default of the spec as a C# expression, or null when it has none.
    /// </summary>
    private string? FallbackOf(string path, JsonObject definition, ModelType type)
    {
        var value = definition["default"];
        switch (value?.GetValueKind())
        {
            case null or JsonValueKind.Null:
                return null;
            case JsonValueKind.Array when value.AsArray().Count == 0:
                return type.Empty;
            case JsonValueKind.Object:
                // An object with defaults of its own is left out: the property is then null.
                var isMap = type.Name.StartsWith("IReadOnlyDictionary<", StringComparison.Ordinal);
                return value.AsObject().Count == 0 && isMap ? type.Empty : null;
            case JsonValueKind.True or JsonValueKind.False or JsonValueKind.Number:
                return value.ToJsonString();
            case JsonValueKind.String:
                var text = value.GetValue<string>();
                return type.IsValue
                    ? $"{type.Name}.{ModelWriter.ConstantOf(text)}"
                    : ModelWriter.Literal(text);
            default:
                rules.Problem(
                    $"{path} has a default that the generator does not know: {value.ToJsonString()}"
                );
                return null;
        }
    }

    private ModelType TypeOf(string path, JsonObject definition, Use use)
    {
        var kind = rules.Kind(path);
        var forms = FormsOf(definition);
        switch (kind)
        {
            case "object":
                if (!forms.All(IsObject))
                {
                    rules.Problem($"{path} is not an object any more: {definition.ToJsonString()}");
                }
                return ModelType.AnyObject(use.IsRequest);
            case "secret":
                return ModelType.Of(
                    rules.FieldClass(path) ?? "Secret",
                    ModelType.Text("a secret").Sample
                );
            case "enum":
                return FieldEnum(path, forms.FirstOrDefault() ?? definition);
        }
        if (forms.Count == 1)
        {
            return TypeOfForm(path, forms[0], kind, use);
        }
        if (forms.All(IsText))
        {
            return ModelType.Text("text");
        }
        if (
            forms.Count == 2
            && forms.Any(IsText)
            && forms.Any(form => form["items"] is JsonObject items && IsText(items))
        )
        {
            return ModelType.Text("text").List() with { Reader = "JsonInput.TextOrList" };
        }
        rules.Problem(
            $"{path} has several forms. Choose one in models.json: {definition.ToJsonString()}"
        );
        return ModelType.Text("");
    }

    private ModelType FieldEnum(string path, JsonObject definition)
    {
        var name = rules.FieldClass(path)!;
        var json = path[(path.IndexOf('.', StringComparison.Ordinal) + 1)..];
        var model = Enumeration(
            name,
            path,
            definition,
            [$"A value of {DocText.Code(json)}."],
            isEarlyAccess: false
        );
        if (
            fieldEnums.TryGetValue(name, out var other)
            && !other.Values!.SequenceEqual(model.Values!)
        )
        {
            rules.Problem($"{path} has other values than the rest of {name}.");
        }
        fieldEnums[name] = model;
        return ModelType.Enumeration(name, model.Values!.FirstOrDefault(""));
    }

    private ModelType TypeOfForm(string path, JsonObject form, string? kind, Use use)
    {
        if (form.ContainsKey("$ref"))
        {
            return TypeOfSchema(path, Schemas.References(form).Single());
        }
        if (form["enum"] is JsonArray { Count: > 0 } && kind is null)
        {
            rules.Problem($"{path} has its own list of values. Name its class in models.json.");
        }
        switch (JsonText.Member(form, "type"))
        {
            case "string" when JsonText.Member(form, "format") == "date-time":
                return ModelType.Time;
            case "string":
                return ModelType.Text("text");
            case "integer":
                return ModelType.Integer;
            case "boolean":
                return ModelType.Boolean;
            case "array" when form["items"] is JsonObject items:
                return TypeOfItem(path, items, use).List();
            case "object":
                return TypeOfObject(path, form, use);
            case null:
                rules.Problem(
                    $"{path} has a form that the generator does not know: {form.ToJsonString()}"
                );
                return ModelType.Text("");
            case var type:
                rules.Problem($"{path} has a type that the generator does not know: {type}");
                return ModelType.Text("");
        }
    }

    private ModelType TypeOfSchema(string path, string schema)
    {
        if (rules.ClassOf(schema) is not { } name)
        {
            rules.Problem($"{path} holds {schema}, which has no class.");
            return ModelType.Text("");
        }
        var definition = schemas[schema]!.AsObject();
        if (definition.ContainsKey("enum"))
        {
            return ModelType.Enumeration(name, Schemas.Values(definition).FirstOrDefault(""));
        }
        // Only a caller must set the required fields, and then new() does not compile.
        var isSet = uses[schema].IsRequest && Schemas.Required(definition).Count > 0;
        return ModelType.Of(name, () => Sample(schema)) with { Empty = isSet ? "null!" : "new()" };
    }

    /// <summary>
    /// Returns the type of the values in a list or a map, which cannot hold null.
    /// </summary>
    private ModelType TypeOfItem(string path, JsonObject definition, Use use)
    {
        if (Schemas.IsNullable(definition))
        {
            rules.Problem($"{path} holds values that can be null, which the SDK does not read.");
        }
        return Schemas.IsAny(definition) ? ModelType.Any : TypeOf(path, definition, use);
    }

    private ModelType TypeOfObject(string path, JsonObject form, Use use)
    {
        var values = form["additionalProperties"];
        if (form["patternProperties"] is JsonObject patterns)
        {
            if (patterns.Count != 1 || values is JsonObject)
            {
                rules.Problem($"{path} is a map with several kinds of keys: {form.ToJsonString()}");
            }
            values = patterns.LastOrDefault().Value;
        }
        // A map with values of several types, or of any type, is an object with any content.
        return values is JsonObject { Count: > 0 } value && !value.ContainsKey("anyOf")
            ? TypeOfItem(path, value, use).Map()
            : ModelType.AnyObject(use.IsRequest);
    }

    /// <summary>
    /// Returns the forms that a value can have, without null.
    /// </summary>
    private static List<JsonObject> FormsOf(JsonObject definition) =>
        definition["anyOf"] is JsonArray forms
            ?
            [
                .. forms
                    .Select(form => form!.AsObject())
                    .Where(form => JsonText.Member(form, "type") != "null"),
            ]
            : [definition];

    private static bool IsBoolean(JsonObject definition) =>
        FormsOf(definition).All(form => JsonText.Member(form, "type") == "boolean");

    private static bool IsText(JsonObject form) => JsonText.Member(form, "type") == "string";

    private static bool IsObject(JsonObject form) =>
        form.ContainsKey("$ref") || JsonText.Member(form, "type") == "object";

    private Model Enumeration(
        string name,
        string path,
        JsonObject definition,
        List<string> description,
        bool isEarlyAccess
    )
    {
        var values = Schemas.Values(definition);
        if (values.Count == 0 || values.Count != definition["enum"]!.AsArray().Count)
        {
            rules.Problem($"{path} is not a list of texts any more: {definition.ToJsonString()}");
        }
        description.Add(
            "The properties are the values that this version knows. The API can add values, and "
                + "a new one keeps its text."
        );
        return new Model
        {
            Name = name,
            Description = WithStage(description, isEarlyAccess),
            IsEarlyAccess = isEarlyAccess,
            Values = values,
        };
    }

    private static List<string> WithStage(List<string> description, bool isEarlyAccess) =>
        isEarlyAccess ? [.. description, EarlyAccessText] : description;

    private JsonObject Sample(string schema)
    {
        var sample = new JsonObject();
        foreach (var (json, definition) in Shown(schema))
        {
            var path = $"{schema}.{json}";
            var type = Schemas.IsAny(definition)
                ? ModelType.Any
                : TypeOf(path, definition, uses[schema]);
            var value = type.Sample();
            sample[json] = IsRedacted(path, json, definition)
                ? JsonNode.Parse(value.ToJsonString().Replace("text", "a secret"))
                : value;
        }
        return sample;
    }

    private string WhereUsed(Use use)
    {
        List<string> sentences = [];
        if (use.Sends.Count > 0)
        {
            sentences.Add($"Sent by {Some(use.Sends.Select(DocText.Code))}.");
        }
        if (use.Returns.Count > 0)
        {
            sentences.Add($"Returned by {Some(use.Returns.Select(DocText.Code))}.");
        }
        if (sentences.Count == 0)
        {
            var parents = use
                .Parents.Select(rules.ClassOf)
                .OfType<string>()
                .Order(StringComparer.Ordinal);
            sentences.Add(
                use.Parents.Count > 0
                    ? $"A part of {Some(parents.Select(DocText.Link))}."
                    : $"Sent by {Some(use.Queries.Select(DocText.Code))}."
            );
        }
        return string.Join(" ", sentences);
    }

    /// <summary>
    /// Names up to three items, and says how many more there are.
    /// </summary>
    private static string Some(IEnumerable<string> items)
    {
        var all = items.ToList();
        return all.Count switch
        {
            // Only a schema without a class uses it, which is a problem of its own.
            0 => "",
            1 => all[0],
            <= 3 => $"{string.Join(", ", all[..^1])} or {all[^1]}",
            _ => $"{string.Join(", ", all[..3])} and {all.Count - 3} more",
        };
    }

    /// <summary>A request body that holds only a list.</summary>
    /// <param name="Schema">The name of the schema.</param>
    /// <param name="Json">The name of the list in JSON.</param>
    /// <param name="Type">The type of the list.</param>
    internal sealed record ListBody(string Schema, string Json, ModelType Type);

    /// <summary>Where a schema is used.</summary>
    private sealed class Use
    {
        public bool IsRequest { get; set; }

        public bool IsReply { get; set; }

        public bool IsReleased { get; set; }

        /// <summary>Whether a request that creates something can hold it.</summary>
        public bool IsCreate { get; set; }

        /// <summary>The methods that send it in a query.</summary>
        public SortedSet<string> Queries { get; } = new(StringComparer.Ordinal);

        /// <summary>The methods whose request is or lists it.</summary>
        public SortedSet<string> Sends { get; } = new(StringComparer.Ordinal);

        /// <summary>The methods whose reply is or lists it.</summary>
        public SortedSet<string> Returns { get; } = new(StringComparer.Ordinal);

        public SortedSet<string> Parents { get; } = new(StringComparer.Ordinal);
    }
}
