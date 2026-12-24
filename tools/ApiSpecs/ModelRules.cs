using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ApiSpecs;

/// <summary>
/// The decisions of models.json: the name of each class, and the fields that need care.
/// </summary>
internal sealed partial class ModelRules
{
    /// <summary>Starts a row that hides each field of that name in every model.</summary>
    private const string EveryModel = "*.";

    /// <summary>Marks a field that the SDK has no way to clear, although null does it.</summary>
    private const string NoClear = "no-clear";

    private const string OneOfTwoRows =
        " a row in models.json: redacted. Or give the field a row: shown, with its form and a "
        + "reason.";

    private static readonly HashSet<string> ModelKeys =
    [
        "schema",
        "class",
        "as",
        "fields",
        "of",
        "adds",
        "form",
        "reason",
    ];

    private static readonly HashSet<string?> NotClasses =
    [
        "page",
        "empty",
        "omitted",
        "list",
        "client",
        "same",
    ];

    private static readonly HashSet<string> FieldKeys = ["field", "as", "class", "form", "reason"];

    private static readonly HashSet<string?> FieldKinds =
    [
        "omitted",
        "object",
        "enum",
        "secret",
        "redacted",
        "shown",
        NoClear,
    ];

    /// <summary>
    /// The decisions that hold only for one form of a value. For the others, a new form changes
    /// the public API, or nobody sees the value.
    /// </summary>
    private static readonly HashSet<string?> NeedForm = ["omitted", "enum", "secret", "shown"];

    private readonly SortedDictionary<string, JsonObject> models = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, JsonObject> fields = new(StringComparer.Ordinal);
    private readonly HashSet<string> classes = [];
    private readonly JsonObject names;
    private readonly JsonObject notes;
    private readonly JsonObject spelling;
    private readonly HashSet<(string Part, string Key)> used = [];
    private readonly List<string> problems = [];

    /// <param name="document">The content of models.json.</param>
    /// <param name="methods">The content of methods.json, which has what a note can name.</param>
    public ModelRules(JsonObject document, JsonObject methods)
    {
        if (
            !JsonText.HasExactly(document, "names", "notes", "spelling", "models", "fields")
            || document["names"] is not JsonObject names
            || document["notes"] is not JsonObject notes
            || document["spelling"] is not JsonObject spelling
        )
        {
            throw new InvalidDataException(
                "models.json must have exactly the keys names, notes, spelling, models and fields."
            );
        }
        this.names = names;
        this.notes = notes;
        this.spelling = spelling;
        foreach (var row in JsonText.Objects(document, "models"))
        {
            AddModel(row);
        }
        foreach (var (schema, row) in Shared)
        {
            var of = JsonText.Member(row, "of")!;
            if (!models.TryGetValue(of, out var other) || !other.ContainsKey("class"))
            {
                problems.Add($"models.json: {schema} shares the class of {of}, which has none.");
            }
        }
        foreach (var row in JsonText.Objects(document, "fields"))
        {
            AddField(row);
        }
        CheckNotes(methods);
    }

    /// <summary>
    /// The rows of the schemas that share the class of another one, by their schema.
    /// </summary>
    public IEnumerable<KeyValuePair<string, JsonObject>> Shared =>
        models.Where(model => model.Value.ContainsKey("of"));

    /// <summary>
    /// Returns every problem, with one for each row that nothing used. Call it last.
    /// </summary>
    public List<string> Problems()
    {
        (string, IEnumerable<string>)[] parts =
        [
            ("names", names.Select(name => name.Key)),
            ("notes", notes.Select(note => note.Key)),
            ("spelling", spelling.Select(word => word.Key)),
            ("models", models.Keys),
            ("fields", fields.Keys),
        ];
        return
        [
            .. problems,
            .. from part in parts
            from key in part.Item2
            where !used.Contains((part.Item1, key))
            select $"models.json has a row for {key} in {part.Item1}, which no model uses.",
        ];
    }

    public void Problem(string problem) => problems.Add(problem);

    /// <summary>Returns the row of a schema, or null after it adds a problem.</summary>
    public JsonObject? Model(string schema)
    {
        used.Add(("models", schema));
        if (models.TryGetValue(schema, out var row))
        {
            return row;
        }
        problems.Add(
            $"The schema {schema} has no row in models.json. If the spec renamed it, keep the "
                + "class and change its schema."
        );
        return null;
    }

    /// <summary>Returns the class of a schema, or null when it has none.</summary>
    public string? ClassOf(string schema) =>
        Model(schema) is { } row ? JsonText.Member(row, "class") : null;

    /// <summary>
    /// Returns what a schema without a class is, such as page, or null when it has a class.
    /// </summary>
    public string? NotClass(string schema) =>
        Model(schema) is { } row ? JsonText.Member(row, "as") : null;

    /// <summary>
    /// Returns what models.json says about the value of a field, or null.
    /// </summary>
    public string? Kind(string field) => Row(field) is NoClear ? null : Row(field);

    /// <summary>
    /// Returns whether the SDK can clear a field that null clears. A row can say no.
    /// </summary>
    public bool HasClear(string field, bool isClearable)
    {
        if (Row(field) != NoClear)
        {
            return isClearable;
        }
        if (!isClearable)
        {
            problems.Add($"{field} is not cleared by null, so it needs no row for that.");
        }
        return false;
    }

    /// <summary>Returns the class that the row of a field names, or null.</summary>
    public string? FieldClass(string field) => JsonText.Member(fields[field], "class");

    /// <summary>
    /// Adds a problem if a field can hold a credential and nobody has decided what to do.
    /// </summary>
    public void CheckSensitive(string field, string json, JsonObject definition)
    {
        var isSensitive =
            Sensitive().IsMatch(json)
            || SensitiveWord().IsMatch(Words(json))
            || Schemas.IsPassword(definition);
        if (isSensitive && Kind(field) is null)
        {
            problems.Add(
                $"{field} can hold a credential. Give it a row in models.json: secret, redacted "
                    + "or omitted, or shown with its form and a reason."
            );
        }
    }

    /// <summary>
    /// Adds a problem if a schema or one of its fields has another form than when models.json
    /// decided about it.
    /// </summary>
    public void CheckForms(string schema, JsonObject definition)
    {
        CheckForm(schema, models.GetValueOrDefault(schema), definition);
        foreach (var (name, field) in Schemas.ShownProperties(definition))
        {
            var path = $"{schema}.{name}";
            CheckForm(path, fields.GetValueOrDefault(path), field);
        }
    }

    /// <summary>
    /// Adds a problem if the spec advises against a field, and no note says what to use.
    /// </summary>
    public void CheckDeprecated(string field, JsonObject definition)
    {
        if (JsonText.Member(definition, "deprecated") == "true" && Note(field).Length == 0)
        {
            problems.Add(
                $"{field} is deprecated. Give it a note in models.json that says what to use, or "
                    + "omit it."
            );
        }
    }

    /// <summary>
    /// Returns whether the text of a model leaves out a field that can hold any content. The spec
    /// cannot say that it never holds a credential, so models.json must decide for each name.
    /// </summary>
    public bool RedactsAnyContent(string field, string json) =>
        RedactsInEveryModel($"{field} can hold any content", json);

    /// <summary>
    /// Returns whether the text of a model leaves out a field that can hold personal data. Its own
    /// row decides, or else the row for its name in every model.
    /// </summary>
    public bool RedactsPersonalData(string field, string json)
    {
        var isPersonal = Personal().IsMatch(field) || PersonalWord().IsMatch(Words(json));
        return isPersonal
            && Kind(field) is null
            && RedactsInEveryModel($"{field} can hold personal data", json);
    }

    /// <summary>
    /// Returns the .NET name of a field: the one for its model, or else the one for its name.
    /// </summary>
    public string NameOf(string field, string json)
    {
        used.Add(("names", field));
        if (JsonText.Member(names, field) is { } own)
        {
            return own;
        }
        used.Add(("names", json));
        return JsonText.Member(names, json)
            ?? string.Concat(
                json.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(DocText.Capitalize)
            );
    }

    /// <summary>
    /// Returns what models.json adds to the documentation of a schema or a field, or nothing.
    /// </summary>
    public string Note(string key)
    {
        used.Add(("notes", key));
        return JsonText.Member(notes, key) ?? "";
    }

    /// <summary>
    /// Corrects the spelling of a description, which becomes public documentation.
    /// </summary>
    public string Spell(string description)
    {
        foreach (var (word, correct) in spelling)
        {
            if (description.Contains(word, StringComparison.Ordinal))
            {
                used.Add(("spelling", word));
                description = description.Replace(word, correct!.GetValue<string>());
            }
        }
        return description;
    }

    private void AddModel(JsonObject row)
    {
        var schema = JsonText.Member(row, "schema");
        var kind = JsonText.Member(row, "as");
        var name = JsonText.Member(row, "class");
        var isValid =
            row.All(member => ModelKeys.Contains(member.Key))
            && (kind is null) != (name is null)
            && (kind is null || NotClasses.Contains(kind))
            && (kind == "client") == row.ContainsKey("fields")
            && (kind == "same") == row.ContainsKey("of")
            && (kind == "omitted") == row.ContainsKey("form")
            && (kind == "same" || !row.ContainsKey("adds"));
        if (schema is null || !isValid)
        {
            problems.Add(
                $"models.json: a model needs a schema, and class or as: {row.ToJsonString()}"
            );
            return;
        }
        if (kind is "omitted" or "client" && !row.ContainsKey("reason"))
        {
            problems.Add($"models.json: {schema} needs a reason.");
        }
        if (!models.TryAdd(schema, row))
        {
            problems.Add($"models.json lists the schema {schema} twice.");
        }
        if (name is not null && !classes.Add(name))
        {
            problems.Add($"models.json uses the class {name} twice.");
        }
        CheckCapitals(name);
    }

    private void AddField(JsonObject row)
    {
        var field = JsonText.Member(row, "field");
        var kind = JsonText.Member(row, "as");
        var name = JsonText.Member(row, "class");
        var isValid =
            row.All(member => FieldKeys.Contains(member.Key))
            && FieldKinds.Contains(kind)
            && NeedForm.Contains(kind) == row.ContainsKey("form")
            && (kind != "enum" || name is not null);
        if (
            field is null
            || !isValid
            || (field.StartsWith(EveryModel, StringComparison.Ordinal) && kind != "redacted")
        )
        {
            problems.Add($"models.json has an invalid field: {row.ToJsonString()}");
            return;
        }
        if (kind is "omitted" or "object" or "shown" or NoClear && !row.ContainsKey("reason"))
        {
            problems.Add($"models.json: {field} needs a reason.");
        }
        if (!fields.TryAdd(field, row))
        {
            problems.Add($"models.json lists the field {field} twice.");
        }
        if (kind == "enum" && classes.Contains(name!))
        {
            problems.Add($"models.json uses the class {name} twice.");
        }
        CheckCapitals(name);
    }

    /// <summary>
    /// A class name writes an acronym as a word, such as ApiKeyRead for the schema APIKeyRead.
    /// </summary>
    private void CheckCapitals(string? name)
    {
        if (name is not null && Acronym().IsMatch(name))
        {
            problems.Add($"models.json: write the acronym in {name} as a word.");
        }
    }

    private void CheckNotes(JsonObject methods)
    {
        var known = JsonText.Objects(methods, "methods").Select(TargetMethods.CallOf).ToHashSet();
        foreach (var (key, note) in notes)
        {
            foreach (Match match in Method().Matches(note!.GetValue<string>()))
            {
                if (!known.Contains(match.Value))
                {
                    problems.Add(
                        $"models.json: the note for {key} names {match.Value}, which is not in "
                            + "methods.json."
                    );
                }
            }
        }
    }

    private string? Row(string field)
    {
        used.Add(("fields", field));
        return fields.TryGetValue(field, out var row) ? JsonText.Member(row, "as") : null;
    }

    private void CheckForm(string name, JsonObject? row, JsonObject definition)
    {
        if (row is null || JsonText.Member(row, "form") is not { } decided)
        {
            return;
        }
        var form = Schemas.Form(definition);
        if (form != decided)
        {
            problems.Add(
                $"{name} is {form} now, and its row in models.json is for {decided}. Decide again."
            );
        }
    }

    private bool RedactsInEveryModel(string problem, string json)
    {
        var kind = Kind(EveryModel + json);
        if (kind is null)
        {
            problems.Add($"{problem}. Give {EveryModel}{json}{OneOfTwoRows}");
        }
        return kind == "redacted";
    }

    /// <summary>Returns a name such as clientIP as client_ip.</summary>
    private static string Words(string json) => StartOfWord().Replace(json, "_").ToLowerInvariant();

    /// <summary>
    /// A field with such a name can hold a credential, so models.json must say what it is.
    /// </summary>
    [GeneratedRegex(
        "secret|token|passw|credential|private|bearer|auth|jwk|header|cookie|session"
            + "|invite_code|signature|certificate|url|(api|access)_?key",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
    )]
    private static partial Regex Sensitive();

    /// <summary>
    /// As <see cref="Sensitive"/>, for names that are also a part of harmless words.
    /// </summary>
    [GeneratedRegex(
        "(?<![a-z])(signing_?key|encryption_?key|ssh_?key|connection_?string|dsn|jwt|passphrase"
            + "|pwd|otp|recovery_?code|webhook|uri)s?(?![a-z])"
    )]
    private static partial Regex SensitiveWord();

    /// <summary>
    /// A field with such a name, after its schema, can hold the name of a person or an address.
    /// </summary>
    [GeneratedRegex(
        @"\..*(mail|phone|mobile|avatar|picture|photo|birth|gender|address|nickname"
            + "|surname|(first|last|full|middle|given|family|display|user|member"
            + @"|person)_?name)|(User|Member|Person|Invite)[^.]*\.name$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
    )]
    private static partial Regex Personal();

    /// <summary>
    /// As <see cref="Personal"/>, for names that are also a part of harmless words.
    /// </summary>
    [GeneratedRegex(
        "(?<![a-z])(ssn|national_?id|passport|dob|birth|tel|street|city|ip|contact)s?(?![a-z])"
    )]
    private static partial Regex PersonalWord();

    /// <summary>
    /// Two capitals in a row, unless the second starts a word, as in <c>UserARead</c>.
    /// </summary>
    [GeneratedRegex("[A-Z]{2}(?![a-z])")]
    private static partial Regex Acronym();

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex StartOfWord();

    [GeneratedRegex(@"\bpermit\.[A-Za-z]+\.[A-Za-z]+")]
    private static partial Regex Method();
}
