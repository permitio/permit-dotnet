using System.Text.RegularExpressions;

namespace PermitTests;

/// <summary>
/// tests/MigrationSample has each change of the migration guide that the compiler does not find.
/// </summary>
public partial class MigrationSampleTests
{
    internal const string Sample = "tests/MigrationSample";

    [Fact]
    public void The_sample_uses_each_text_that_the_guide_says_to_search_for()
    {
        var lines = MarkedLines();
        var missing =
            from change in SilentChanges()
            from text in change.Texts
            where !lines.Any(line => line.Id == change.Id && line.Code.Contains(text))
            select $"// {change.Id} behind a line with {text}";
        AssertNone(missing, $"{Sample} needs");
    }

    [Fact]
    public void The_sample_marks_only_changes_that_the_compiler_does_not_find()
    {
        var known = SilentChanges().Select(change => change.Id).ToHashSet();
        var unknown =
            from line in MarkedLines()
            where !known.Contains(line.Id)
            select $"{Sample}/{line.Place}: {line.Id}";
        AssertNone(unknown, "MIGRATION.md does not have these among its silent changes");
    }

    private static void AssertNone(IEnumerable<string> problems, string title)
    {
        var list = string.Join('\n', problems);
        Assert.True(list.Length == 0, $"{title}:\n{list}");
    }

    /// <summary>Returns the changes with the texts of their line "Search for".</summary>
    private static List<(string Id, List<string> Texts)> SilentChanges()
    {
        var guide = File.ReadAllText(Repository.PathOf("MIGRATION.md")).ReplaceLineEndings("\n");
        var chapter = guide.Split("\n## Changes that the compiler does not find\n")[1];
        var changes = chapter
            .Split("\n## ")[0]
            .Split("\n#### ")
            .Skip(1)
            .Select(entry =>
            {
                var search = SearchFor().Match(entry).Groups["texts"].Value;
                var texts = Code().Matches(search).Select(code => code.Groups["text"].Value);
                return (Id: entry[.."DOTNET-2-00".Length], Texts: texts.ToList());
            })
            .ToList();
        Assert.NotEmpty(changes);
        Assert.All(changes, change =>
            Assert.True(change.Texts.Count > 0, $"{change.Id} needs \"Search for\"")
        );
        return changes;
    }

    /// <summary>Returns the lines of the sample that end with an ID.</summary>
    internal static List<(string Id, string Code, string Place)> MarkedLines() =>
        [
            .. from path in Directory.EnumerateFiles(Repository.PathOf(Sample))
            where Path.GetExtension(path) is ".cs" or ".yaml"
            from line in File.ReadLines(path).Index()
            let marker = Marker().Match(line.Item)
            from id in marker.Groups["id"].Captures
            select (
                id.Value,
                line.Item[..marker.Index],
                $"{Path.GetFileName(path)}:{line.Index + 1}"
            ),
        ];

    [GeneratedRegex(@"\*\*Search for:\*\*(?<texts>[\s\S]*?)(\n\n|$)")]
    private static partial Regex SearchFor();

    [GeneratedRegex("`(?<text>[^`]+)`")]
    private static partial Regex Code();

    [GeneratedRegex(@"(//|#) (?<id>DOTNET-2-\d\d)(, (?<id>DOTNET-2-\d\d))*$")]
    private static partial Regex Marker();
}
