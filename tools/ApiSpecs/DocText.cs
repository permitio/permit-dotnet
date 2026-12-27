using System.Text;
using System.Text.RegularExpressions;

namespace ApiSpecs;

/// <summary>Turns text of a spec into the XML documentation of C#.</summary>
internal static partial class DocText
{
    private const int MaxWidth = 100;

    /// <summary>Stands for a space at which a line cannot end.</summary>
    private const char Fixed = '\u00a0';

    private static readonly HashSet<string> Acronyms =
    [
        "id",
        "url",
        "api",
        "pdp",
        "jwks",
        "ttl",
        "ip",
        "urn",
    ];

    /// <summary>
    /// Returns a description as paragraphs. The text of a spec is not XML, so every character that
    /// XML gives a meaning to is escaped, and text between backticks becomes code.
    /// </summary>
    public static IEnumerable<string> Paragraphs(string description) =>
        description.Any(char.IsLetter)
            ? BlankLines().Split(description.Trim()).Select(Paragraph)
            : [];

    /// <summary>Returns text as code.</summary>
    public static string Code(string text) => $"<c>{Escape(text)}</c>";

    /// <summary>Returns a link to a type.</summary>
    public static string Link(string type) => $"<see{Fixed}cref=\"{type}\"/>";

    /// <summary>
    /// Returns the words of a .NET name for a sentence, such as "environment ID".
    /// </summary>
    public static string WordsOf(string name) =>
        string.Join(
            ' ',
            StartOfWord()
                .Split(name)
                .Select(word => word.ToLowerInvariant())
                .Select(word => Acronyms.Contains(word) ? word.ToUpperInvariant() : word)
        );

    public static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>
    /// Writes a documentation comment: the first paragraph as the summary, and the others as the
    /// remarks.
    /// </summary>
    public static void Write(StringBuilder source, string indent, IReadOnlyList<string> paragraphs)
    {
        WriteElement(source, indent, "summary", [paragraphs[0]]);
        if (paragraphs.Count > 1)
        {
            WriteElement(source, indent, "remarks", [.. paragraphs.Skip(1)]);
        }
    }

    private static void WriteElement(
        StringBuilder source,
        string indent,
        string name,
        string[] paragraphs
    )
    {
        var start = indent + "/// ";
        var line = $"{start}<{name}>{paragraphs[0]}</{name}>";
        if (paragraphs.Length == 1 && line.Length <= MaxWidth)
        {
            source.Append(line.Replace(Fixed, ' ')).Append('\n');
            return;
        }
        source.Append(start).Append('<').Append(name).Append(">\n");
        foreach (var paragraph in paragraphs)
        {
            Wrap(source, start, paragraphs.Length == 1 ? paragraph : $"<para>{paragraph}</para>");
        }
        source.Append(start).Append("</").Append(name).Append(">\n");
    }

    private static void Wrap(StringBuilder source, string start, string text)
    {
        var line = new StringBuilder();
        foreach (var word in text.Split(' '))
        {
            if (line.Length > 0 && start.Length + line.Length + 1 + word.Length > MaxWidth)
            {
                source.Append(start).Append(line.Replace(Fixed, ' ')).Append('\n');
                line.Clear();
            }
            line.Append(line.Length > 0 ? " " : "").Append(word);
        }
        source.Append(start).Append(line.Replace(Fixed, ' ')).Append('\n');
    }

    private static string Paragraph(string text)
    {
        var parts = Backticks().Split(Spaces().Replace(text, " ").Trim());
        // Split puts the text of the group, which is the code, at each odd position.
        var paragraph = string.Concat(
            parts.Select((part, position) => position % 2 == 0 ? Escape(part) : Code(part))
        );
        paragraph = Capitalize(paragraph.TrimEnd(',', ';'));
        return ".!?:".Contains(paragraph[^1]) ? paragraph : paragraph + ".";
    }

    private static string Escape(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex BlankLines();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex("(?<!^)(?=[A-Z])")]
    private static partial Regex StartOfWord();

    [GeneratedRegex("`([^`\n]+)`")]
    private static partial Regex Backticks();
}
