using System.Buffers;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
// The end of a secret that a text has: its place in the tree, and where in the text it ends.
using Rest = (int Place, int End);

namespace PermitSDK.Internal;

/// <summary>
/// Finds secrets in a text, in upper or lower case. Each character of a secret can stand there as
/// it is or in one of the forms that servers write: <c>\u00eb</c>, after a backslash,
/// percent-encoded, a space as <c>+</c>, or as an HTML entity.
/// </summary>
/// <remarks>
/// A regular expression cannot do this. One engine of .NET takes years for a secret with many
/// backslashes, and the other one refuses a secret with 1,000 characters. This class reads a text
/// once, from its end, and follows only the secrets whose last characters it has found. Secrets
/// with the same end are one until they differ, so the time does not grow with their number. It
/// grows with the length of a secret that repeats itself, because many ends of it can start at one
/// place of a text. After a fixed number of steps the search stops, and the whole text is hidden.
/// </remarks>
internal sealed partial class SecretFinder
{
    // Four bytes, percent-encoded.
    private const int LongestForm = 12;

    private static readonly UTF8Encoding Utf8 = new();

    // So many take about half a second, and two or three for a secret with a million characters.
    // The errors of 4,000 rules, 1 MiB long, need 3 million.
    private const int MostSteps = 100_000_000;

    // The characters of all secrets, as a tree. Each secret is a path from its last character to
    // its first one, and secrets with the same end share the start of their paths. All paths start
    // at place 0, which has no character. This has the place of the character before another one.
    private readonly Dictionary<(int Place, Rune Before), int> places = [];

    // Whether a secret is complete at each place.
    private readonly List<bool> isComplete = [false];

    private readonly int mostSteps;

    /// <summary>Creates a finder.</summary>
    /// <param name="secrets">What to find. None of them is empty.</param>
    /// <param name="mostSteps">A search with more steps hides the whole text.</param>
    public SecretFinder(IEnumerable<string> secrets, int mostSteps = MostSteps)
    {
        this.mostSteps = mostSteps;
        foreach (var secret in secrets)
        {
            var place = 0;
            foreach (var character in secret.EnumerateRunes().Reverse())
            {
                var key = (place, Rune.ToUpperInvariant(character));
                if (!places.TryGetValue(key, out place))
                {
                    place = isComplete.Count;
                    places.Add(key, place);
                    isComplete.Add(false);
                }
            }
            isComplete[place] = true;
        }
    }

    /// <summary>Returns a text with a marker in place of each secret.</summary>
    public string Replace(string text, string marker)
    {
        if (EndsIn(text) is not { } ends)
        {
            return marker;
        }
        var replaced = new StringBuilder();
        for (var at = 0; at < text.Length; )
        {
            if (ends[at] > 0)
            {
                replaced.Append(marker);
                // Another secret can start inside this one and end after it.
                for (var end = ends[at]; at < end; at++)
                {
                    end = Math.Max(end, ends[at]);
                }
            }
            else
            {
                replaced.Append(text[at++]);
            }
        }
        return replaced.ToString();
    }

    /// <summary>
    /// Returns for each place in a text where the longest secret ends that starts there, or 0. A
    /// secret inside another one then leaves nothing of it. Returns null if the search would take
    /// too long.
    /// </summary>
    private int[]? EndsIn(string text)
    {
        var ends = new int[text.Length];
        // This reads from the end, so the rest of a secret is known before what comes before it.
        // Each list has the rests that start at one place in the text, and an empty one. A new
        // place clears the list of one that no form can reach.
        var rests = new List<Rest>[LongestForm + 1];
        for (var i = 0; i < rests.Length; i++)
        {
            rests[i] = [];
        }
        rests[text.Length % rests.Length].Add((0, text.Length));
        var steps = 0;
        for (var at = text.Length - 1; at >= 0; at--)
        {
            var here = rests[at % rests.Length];
            here.Clear();
            foreach (var (character, length) in CharactersAt(text, at))
            {
                var after = rests[(at + length) % rests.Length];
                steps += after.Count;
                if (steps > mostSteps)
                {
                    return null;
                }
                ends[at] = Math.Max(ends[at], Extend(after, character, here));
            }
            here.Add((0, at));
        }
        return ends;
    }

    /// <summary>Puts a character before each rest that it fits.</summary>
    /// <param name="after">The rests that start after the character.</param>
    /// <param name="character">The character.</param>
    /// <param name="here">Gets the longer rests, which start with the character.</param>
    /// <returns>Where the longest secret ends that is complete now, or 0.</returns>
    private int Extend(List<Rest> after, Rune character, List<Rest> here)
    {
        var longest = 0;
        var known = here.Count;
        foreach (var (place, end) in after)
        {
            if (places.TryGetValue((place, character), out var before))
            {
                here.Add((before, end));
                longest = isComplete[before] ? Math.Max(longest, end) : longest;
            }
        }
        // Two forms of one character can start here, such as \ and \\, and give the same rests.
        if (known > 0)
        {
            CollectionsMarshal.SetCount(here, Merge(CollectionsMarshal.AsSpan(here), known));
        }
        return longest;
    }

    /// <summary>Leaves only the longer one of two rests with the same place in the tree.</summary>
    /// <param name="rests">The rests. No two of one form have the same place.</param>
    /// <param name="known">How many of them belong to the first form.</param>
    /// <returns>How many are left, at the start of the span.</returns>
    private int Merge(Span<Rest> rests, int known)
    {
        // This array can have old numbers in it, so an index counts only if its rest is the same.
        var indexes = ArrayPool<int>.Shared.Rent(isComplete.Count);
        for (var i = 0; i < known; i++)
        {
            indexes[rests[i].Place] = i;
        }
        var count = known;
        foreach (var rest in rests[known..])
        {
            var index = indexes[rest.Place];
            if (index < 0 || index >= known || rests[index].Place != rest.Place)
            {
                rests[count++] = rest;
            }
            else if (rests[index].End < rest.End)
            {
                rests[index] = rest;
            }
        }
        ArrayPool<int>.Shared.Return(indexes);
        return count;
    }

    /// <summary>
    /// Returns the characters that a place in a text can stand for, each with the length of its
    /// form.
    /// </summary>
    private static IEnumerable<(Rune Character, int Length)> CharactersAt(string text, int at)
    {
        if (Rune.TryGetRuneAt(text, at, out var itself))
        {
            yield return (Rune.ToUpperInvariant(itself), itself.Utf16SequenceLength);
        }
        var form = Form().Match(text, at);
        if (form.Success && Rune.TryGetRuneAt(Decode(form.Value), 0, out var decoded))
        {
            yield return (Rune.ToUpperInvariant(decoded), form.Length);
        }
    }

    private static string Decode(string form) =>
        form switch
        {
            ['+'] => " ",
            ['&', ..] => WebUtility.HtmlDecode(form),
            ['%', ..] => Utf8.GetString(BytesOf(form, "%")),
            ['\\', 'u' or 'U', ..] => Encoding.BigEndianUnicode.GetString(BytesOf(form, "\\u")),
            [_, 'b'] => "\b",
            [_, 'f'] => "\f",
            [_, 'n'] => "\n",
            [_, 'r'] => "\r",
            [_, 't'] => "\t",
            _ => form[1..],
        };

    private static byte[] BytesOf(string form, string prefix) =>
        Convert.FromHexString(form.Replace(prefix, "", StringComparison.OrdinalIgnoreCase));

    // One form of one character, which starts where the search does.
    [GeneratedRegex(
        """
        \G(?: \+ | &\#?\w{1,8};
            | \\u d[89ab][0-9a-f]{2} \\u d[c-f][0-9a-f]{2} | \\u[0-9a-f]{4} | \\[^u]
            | %[0-7][0-9a-f] | %[cd][0-9a-f] %[89ab][0-9a-f]
            | %e[0-9a-f] (?:%[89ab][0-9a-f]){2} | %f[0-9a-f] (?:%[89ab][0-9a-f]){3} )
        """,
        RegexOptions.IgnoreCase
            | RegexOptions.CultureInvariant
            | RegexOptions.IgnorePatternWhitespace
    )]
    private static partial Regex Form();
}
