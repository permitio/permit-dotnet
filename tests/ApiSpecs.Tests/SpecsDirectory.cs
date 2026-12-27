using System.Text.Json.Nodes;

namespace ApiSpecs.Tests;

/// <summary>A copy of the committed api-specs that a test can damage.</summary>
internal sealed class SpecsDirectory : IDisposable
{
    public SpecsDirectory()
    {
        var committed = System.IO.Path.Combine(AppContext.BaseDirectory, "api-specs");
        foreach (var file in Directory.EnumerateFiles(committed))
        {
            File.Copy(file, FileOf(System.IO.Path.GetFileName(file)));
        }
    }

    public string Path { get; } = Directory.CreateTempSubdirectory("api-specs-").FullName;

    public string FileOf(string name) => System.IO.Path.Combine(Path, name);

    public void Edit(string name, Action<JsonObject> change)
    {
        var json = JsonText.Read(FileOf(name));
        change(json);
        File.WriteAllText(FileOf(name), JsonText.Write(json));
    }

    /// <summary>Changes the pinned control plane spec as a refresh would.</summary>
    public void Refresh(Action<JsonObject> change)
    {
        var spec = JsonText.Read(PinnedSpecs.FileOf(Path, PinnedSpecs.ControlPlane));
        change(spec);
        var source = JsonText.Read(PinnedSpecs.SourcesFile(Path))[PinnedSpecs.ControlPlane]!;
        SpecRefresh.Pin(
            Path,
            PinnedSpecs.ControlPlane,
            spec.ToJsonString(),
            source.AsObject(),
            "2026-01-01"
        );
    }

    public Dictionary<string, string> Contents() =>
        Directory.EnumerateFiles(Path).ToDictionary(file => file, File.ReadAllText);

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
