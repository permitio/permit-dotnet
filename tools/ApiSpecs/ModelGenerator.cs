using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>
/// Generates the models from the pinned spec of the API and the routes from operations.json, and
/// compares them with the committed ones.
/// </summary>
internal static class ModelGenerator
{
    public const string Models = "src/permit/Api/";
    public const string ListBodies = "src/permit/Internal/ListBodies.g.cs";
    public const string Samples = "tests/PermitTests/model-samples.json";

    /// <summary>
    /// Returns the text of each file by its path in the repository. Adds each problem of the specs
    /// and of the decisions, and then returns no file.
    /// </summary>
    public static SortedDictionary<string, string> Generate(string specs, List<string> problems)
    {
        var pinned = PinnedSpecs.Load(specs, problems);
        problems.AddRange(
            Corrections.Apply(JsonText.Read(Path.Combine(specs, "corrections.json")), pinned)
        );
        return Generate(pinned[PinnedSpecs.ControlPlane], DecisionFiles.Read(specs), problems);
    }

    /// <param name="spec">The corrected spec of the API.</param>
    /// <param name="decisions">The other files of api-specs.</param>
    /// <param name="problems">Receives each problem.</param>
    public static SortedDictionary<string, string> Generate(
        JsonObject spec,
        DecisionFiles decisions,
        List<string> problems
    )
    {
        var rules = new ModelRules(decisions.Models, decisions.Methods);
        var plan = ModelPlan.Of(spec, decisions, rules);
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        problems.AddRange(rules.Problems());
        if (problems.Count > 0)
        {
            return files;
        }
        foreach (var model in plan.Models)
        {
            files.Add($"{Models}{model.Name}.g.cs", ModelWriter.Write(model));
        }
        files.Add(ListBodies, ModelWriter.WriteListBodies(plan.ListBodies));
        files.Add(RouteWriter.File, RouteWriter.Write(decisions.Registry));
        files.Add(Samples, SamplesOf(plan));
        return files;
    }

    /// <summary>
    /// Writes the files, and deletes those that an earlier run wrote and this one does not.
    /// </summary>
    public static void Write(string repository, IReadOnlyDictionary<string, string> files)
    {
        foreach (var stale in Stale(repository, files))
        {
            File.Delete(Path.Combine(repository, stale));
        }
        foreach (var (name, text) in files)
        {
            var file = Path.Combine(repository, name);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }
    }

    /// <summary>Returns a problem for each committed file that is not the generated one.</summary>
    public static List<string> Compare(string repository, IReadOnlyDictionary<string, string> files)
    {
        List<string> problems =
        [
            .. Stale(repository, files).Select(file => $"{file} is not generated any more."),
        ];
        foreach (var (name, text) in files)
        {
            var file = Path.Combine(repository, name);
            if (!File.Exists(file))
            {
                problems.Add($"{name} is missing.");
            }
            else if (File.ReadAllText(file) != text)
            {
                problems.Add($"{name} differs from what the generator writes.");
            }
        }
        return problems;
    }

    private static List<string> Stale(string repository, IReadOnlyDictionary<string, string> files)
    {
        var directory = Path.Combine(repository, Models);
        return Directory.Exists(directory)
            ?
            [
                .. Directory
                    .EnumerateFiles(directory, "*.g.cs")
                    .Select(file => Models + Path.GetFileName(file))
                    .Where(file => !files.ContainsKey(file))
                    .Order(StringComparer.Ordinal),
            ]
            : [];
    }

    /// <summary>
    /// Returns one line for each model with fields: a JSON value that has all of them, and what
    /// the tests must know to read and write it.
    /// </summary>
    private static string SamplesOf(ModelPlan plan)
    {
        var lines =
            from model in plan.Models
            where model.Values is null
            let sample = new JsonObject
            {
                ["class"] = model.Name,
                ["request"] = model.IsRequest,
                ["reply"] = model.IsReply,
                ["required"] = NamesOf(model.Fields.Where(field => field.IsRequired)),
                ["nullable"] = NamesOf(model.Fields.Where(field => !model.HasValue(field))),
                ["clear"] = NamesOf(model.Fields.Where(field => field.HasClear)),
                ["names"] = new JsonObject(
                    model.Fields.Select(field =>
                        KeyValuePair.Create(field.Json, (JsonNode?)field.Name)
                    )
                ),
                ["json"] = plan.SampleOf(model),
            }
            select sample.ToJsonString();
        return $"[\n{string.Join(",\n", lines)}\n]\n";
    }

    private static JsonArray NamesOf(IEnumerable<ModelField> fields) =>
        new([.. fields.Select(field => (JsonNode?)field.Json)]);
}

/// <summary>What the SDK decided about the operations of the spec.</summary>
/// <param name="Registry">The content of operations.json.</param>
/// <param name="Methods">The content of methods.json.</param>
/// <param name="Behaviour">The content of behaviour.json.</param>
/// <param name="Models">The content of models.json.</param>
internal sealed record DecisionFiles(
    JsonObject Registry,
    JsonObject Methods,
    JsonObject Behaviour,
    JsonObject Models
)
{
    public static DecisionFiles Read(string directory)
    {
        return new(File("operations"), File("methods"), File("behaviour"), File("models"));

        JsonObject File(string name) => JsonText.Read(Path.Combine(directory, name + ".json"));
    }
}
