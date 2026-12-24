namespace PermitTests;

/// <summary>Files of the repository that tests compare with the SDK.</summary>
internal static class Repository
{
    private static readonly string Root = FindRoot();

    public static string PathOf(string path) => Path.Combine(Root, path);

    private static string FindRoot()
    {
        for (var folder = AppContext.BaseDirectory; folder is not null; )
        {
            if (File.Exists(Path.Combine(folder, "Permit.sln")))
            {
                return folder;
            }
            folder = Path.GetDirectoryName(folder);
        }
        throw new InvalidOperationException("The tests must run inside the repository.");
    }
}
