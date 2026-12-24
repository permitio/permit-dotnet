using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>Finds where the pinned specs and the decisions about them disagree.</summary>
internal static class SpecCheck
{
    /// <summary>Returns every problem in the files of a directory such as api-specs.</summary>
    public static List<string> Run(string directory)
    {
        var problems = new List<string>();
        var specs = PinnedSpecs.Load(directory, problems);
        var corrections = JsonText.Read(Path.Combine(directory, "corrections.json"));
        problems.AddRange(Corrections.Apply(corrections, specs));
        var registry = Registry(directory);
        problems.AddRange(OperationRegistry.Check(registry, Methods(directory), specs));
        problems.AddRange(
            Behaviour.Check(
                JsonText.Read(Path.Combine(directory, "behaviour.json")),
                specs[PinnedSpecs.ControlPlane],
                OperationRegistry.CoveredApiRoutes(registry),
                Corrections.Ids(corrections)
            )
        );
        return problems;
    }

    /// <summary>Counts what the files of a directory decide.</summary>
    public static string Summary(string directory) =>
        OperationRegistry.Summary(Registry(directory), Methods(directory));

    private static JsonObject Registry(string directory) =>
        JsonText.Read(Path.Combine(directory, "operations.json"));

    private static JsonObject Methods(string directory) =>
        JsonText.Read(Path.Combine(directory, "methods.json"));
}
