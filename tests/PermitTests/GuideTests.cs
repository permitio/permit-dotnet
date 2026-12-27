namespace PermitTests;

/// <summary>Keeps the code in docs/adding-operations.md equal to the code that it shows.</summary>
public class GuideTests
{
    private const string Guide = "docs/adding-operations.md";

    private static readonly string[] Sources =
    [
        "src/permit/ConditionSetListOptions.cs",
        "src/permit/ConditionSetsService.cs",
        "src/permit/Permit.cs",
        "src/permit/UsersService.cs",
        "tests/PermitTests/ConditionSetsServiceTests.cs",
    ];

    [Fact]
    public void Shows_the_code_of_the_example_service()
    {
        var code = string.Join('\n', Sources.Select(path => WithoutIndent(ReadText(path))));
        var blocks = ReadText(Guide)
            .Split("```")
            .Where(block => block.StartsWith("csharp\n", StringComparison.Ordinal))
            .Select(block => WithoutIndent(block["csharp\n".Length..].TrimEnd()))
            .ToList();
        Assert.NotEmpty(blocks);
        Assert.All(blocks, block => Assert.Contains(block, code, StringComparison.Ordinal));
    }

    private static string ReadText(string path) =>
        File.ReadAllText(Repository.PathOf(path)).ReplaceLineEndings("\n");

    private static string WithoutIndent(string text) =>
        string.Join('\n', text.Split('\n').Select(line => line.TrimStart()));
}
