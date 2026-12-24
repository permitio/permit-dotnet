using System.Text.RegularExpressions;

namespace PermitTests;

/// <summary>Makes keys out of parts that addresses, servers or Unicode treat specially.</summary>
/// <param name="seed">The same seed gives the same keys.</param>
internal sealed partial class GeneratedKeys(int seed)
{
    private static readonly string[] Parts =
    [
        .. "aZ09-._~!$&'()*+,;=:@/\\?#[]%\"<>^`{|} \t\r\n\0\u007f\u0085".Select(c => $"{c}"),
        .. new[] { "..", "../", "/..", "..\\", "..;", "//", "\\\\", "/users/", "?a=b", "#a" },
        .. "%2F %2f %5C %2E %2e%2e %252F %00 %0A %25 %2 %zz".Split(' '),
        .. new[] { "{user_id}", "null", "user@example.com", "http://example.com" },
        .. new[] { "\u00a0", "\u00e9", "e\u0301", "\u0130", "\u00df", "\u4e2d", "\u0634" },
        .. new[] { "\u200e", "\u200f", "\u202a", "\u202e", "\u2028", "\u2066", "\ufeff" },
        .. new[] { "\uff0e\uff0e", "\uff0f", "\u2215", "\ue000", "\ufffd", "\ufffe", "\ufdd0" },
        .. new[] { "\ud83d\ude00", "\udbff\udfff", "\ud800", "\udc00" },
    ];

    private readonly Random random = new(seed);

    public string Next() =>
        string.Concat(
            Enumerable.Range(0, random.Next(5)).Select(_ => random.GetItems(Parts, 1)[0])
        );

    /// <summary>Whether no path can hold the key.</summary>
    public static bool IsForbidden(string key) =>
        string.IsNullOrWhiteSpace(key)
        || key.Contains('/')
        || key.Split('\\').Any(part => part is "." or "..")
        || Control().IsMatch(key)
        || HalfPair().IsMatch(key);

    /// <summary>Whether the client refuses the key in a call to the PDP.</summary>
    public static bool IsForbiddenForPdp(string key) =>
        IsForbidden(key)
        || key.IndexOfAny(['\\', '?', '#']) >= 0
        || key.EndsWith(';')
        || Escape().IsMatch(key);

    [GeneratedRegex(@"[\x00-\x1f\x7f-\x9f]")]
    private static partial Regex Control();

    [GeneratedRegex(@"[\ud800-\udbff](?![\udc00-\udfff])|(?<![\ud800-\udbff])[\udc00-\udfff]")]
    private static partial Regex HalfPair();

    [GeneratedRegex("%[0-9a-fA-F]{2}")]
    private static partial Regex Escape();
}
