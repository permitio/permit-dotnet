// Lists the places of an application where code for 1.x of the Permit SDK compiles with 2.0 and can
// act differently. It searches for the texts that the migration guide names. It changes no file.
//
//   dotnet run scan.cs -- MIGRATION.md APPLICATION [--all]
//
// It exits with 0 if it finds nothing, with 1 if it finds something, and with 2 if it cannot start
// or cannot read everything. It prints no code, because a line can hold an API key.

// Without this, .NET downloads a compiler for native code before it runs the file.
#:property PublishAot=false

using System.Text.RegularExpressions;

string[] ignoredFolders =
[
    ".git",
    ".idea",
    ".vs",
    "bin",
    "node_modules",
    "obj",
    "permit-dotnet-2-migration",
];

// A string has room for about a billion characters.
const long largestFile = 1_000_000_000;

if (args is not ([_, _] or [_, _, "--all"]))
{
    return Fail("Usage: dotnet run scan.cs -- MIGRATION.md APPLICATION [--all]");
}
var application = args[1];
var listAll = args.Length == 3;

List<Change> changes;
try
{
    changes = ReadGuide(args[0]);
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    return Fail(error.Message);
}
if (changes.Count == 0)
{
    return Fail($"{args[0]} has no entries of changes that the compiler does not find.");
}
if (changes.Where(change => change.Texts.Count == 0).ToList() is [_, ..] incomplete)
{
    var titles = string.Join(", ", incomplete.Select(change => change.Title));
    return Fail($"{args[0]} has no line \"Search for\" for {titles}.");
}
if (!Directory.Exists(application))
{
    return Fail($"There is no folder {application}.");
}

var unread = new List<string>();
var files = FindFiles(application).Order(StringComparer.Ordinal).ToList();
if (!files.Any(file => Path.GetExtension(file) is ".cs" or ".fs" or ".vb"))
{
    return Fail(string.Join('\n', [$"{application} has no .NET code.", .. unread]));
}

var searches = Searches(RegexOptions.None);

// Visual Basic writes "New Permit(" and "Catch", and the case of a name does not count there.
var basicSearches = Searches(RegexOptions.IgnoreCase);
var hits = files.SelectMany(Search).ToList();
foreach (var change in changes)
{
    var places = hits.Where(hit => hit.Change == change).ToList();
    if (places.Count == 0)
    {
        continue;
    }
    Console.WriteLine(change.Title);
    foreach (var hit in places.Where(hit => listAll || hit.NamesPermit))
    {
        Console.WriteLine($"  {hit.File}:{hit.Line}: {hit.Text}");
    }
    var others = places.Where(hit => !listAll && !hit.NamesPermit).ToList();
    if (others.Count > 0)
    {
        var count = others.Select(hit => hit.File).Distinct().Count();
        var names = count == 1 ? "file that does" : "files that do";
        var lines = others.Count == 1 ? "line" : "lines";
        Console.WriteLine($"  {others.Count} {lines} in {count} {names} not name Permit");
    }
}

if (hits.Count == 0)
{
    Console.WriteLine($"Nothing found in {files.Count} files.");
}
if (hits.Any(hit => !listAll && !hit.NamesPermit))
{
    Console.WriteLine("Add --all to list the lines in files that do not name Permit.");
}
if (unread.Count > 0)
{
    return Fail($"The scan is not complete. It cannot read:\n{string.Join('\n', unread)}");
}
return hits.Count > 0 ? 1 : 0;

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 2;
}

// Returns the entries of the first chapter, each with the texts of its line "Search for".
static List<Change> ReadGuide(string path)
{
    var chapters = File.ReadAllText(path).ReplaceLineEndings("\n").Split("\n## ");
    var chapter = chapters.FirstOrDefault(text =>
        text.StartsWith("Changes that the compiler does not find\n", StringComparison.Ordinal)
    );
    return
    [
        .. from entry in (chapter ?? "").Split("\n#### ").Skip(1)
        let search = Regex.Match(entry, @"\*\*Search for:\*\*([\s\S]*?)(\n\n|$)").Groups[1].Value
        let texts = Regex.Matches(search, "`([^`]+)`").Select(text => text.Groups[1].Value)
        select new Change(entry.Split('\n')[0], [.. texts]),
    ];
}

List<(Change Change, string Text, Regex Pattern)> Searches(RegexOptions options) =>
    [
        .. from change in changes
        from text in change.Texts
        select (change, text, new Regex(Pattern(text), options)),
    ];

List<string> FindFiles(string folder)
{
    var found = new List<string>();
    try
    {
        found.AddRange(Directory.GetFiles(folder));
        foreach (var child in new DirectoryInfo(folder).GetDirectories())
        {
            if (child.LinkTarget is not null)
            {
                unread.Add($"{child.FullName}, a link to a folder");
            }
            else if (!ignoredFolders.Contains(child.Name))
            {
                found.AddRange(FindFiles(Path.Combine(folder, child.Name)));
            }
        }
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException)
    {
        unread.Add(error.Message);
    }
    return found;
}

List<Hit> Search(string path)
{
    string content;
    try
    {
        using var reader = new StreamReader(path);
        if (reader.BaseStream.Length > largestFile)
        {
            unread.Add($"{path}: The file is too large.");
            return [];
        }
        content = reader.ReadToEnd();
    }
    catch (Exception error)
        when (error is IOException or UnauthorizedAccessException or OutOfMemoryException)
    {
        unread.Add($"{path}: {error.Message}");
        return [];
    }
    if (content.Contains('\0'))
    {
        return [];
    }

    var file = Path.GetRelativePath(application, path);
    var namesPermit = Regex.IsMatch(content, "Permit|PERMIT|PDP");
    var found =
        from search in Path.GetExtension(path) == ".vb" ? basicSearches : searches
        from Match match in search.Pattern.Matches(content)
        let line = content.AsSpan(0, match.Index).Count('\n') + 1
        orderby line
        select new Hit(search.Change, file, line, search.Text, namesPermit);
    return [.. found.Distinct()];
}

static string Pattern(string text)
{
    // The code can have other spaces and line breaks than the guide.
    var parts = Regex.Matches(text, @"\w+|[^\w\s]").Select(part => Regex.Escape(part.Value));
    var pattern = string.Join(@"\s*", parts);
    if (char.IsLower(text[0]))
    {
        // "perPage" is not in "DeveloperPage".
        pattern = $@"(?<!\p{{L}}){pattern}";
    }
    if (Regex.Match(text, @"^(new )?(\w+)\($") is not { Success: true } name)
    {
        return pattern;
    }
    var type = name.Groups[2];
    // "new PermitSDK.Permit(" creates a client too.
    var full = name.Groups[1].Success
        ? $@"\bnew\s+(global\s*::\s*)?(\w+\s*\.\s*)*{type}\s*\("
        : pattern;
    // So does "Permit client = new(".
    return $@"{full}|\b{type}\b\??\s+\w+\s*(\{{[^}}]*\}}\s*)?=\s*new\s*\(";
}

internal sealed record Change(string Title, List<string> Texts);

internal sealed record Hit(Change Change, string File, int Line, string Text, bool NamesPermit);
