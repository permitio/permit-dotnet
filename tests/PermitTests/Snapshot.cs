namespace PermitTests;

/// <summary>A committed file with what a reviewer has to see when it changes.</summary>
internal static class Snapshot
{
    /// <summary>
    /// Compares a file of the repository with what it should have. With <c>UPDATE_API=1</c> it
    /// writes the file first.
    /// </summary>
    public static void Check(string file, string actual)
    {
        var path = Repository.PathOf(file);
        if (Environment.GetEnvironmentVariable("UPDATE_API") == "1")
        {
            File.WriteAllText(path, actual);
        }
        var committed = File.ReadAllText(path);
        var removed = LinesOf(committed).Except(LinesOf(actual)).Select(line => $"- {line}");
        var added = LinesOf(actual).Except(LinesOf(committed)).Select(line => $"+ {line}");
        Assert.True(
            committed == actual,
            $"{file} is not up to date. If you want this change, run the tests with UPDATE_API=1 "
                + $"and review the file.\n{string.Join('\n', removed.Concat(added))}"
        );
    }

    private static string[] LinesOf(string text) => text.Split('\n');
}
