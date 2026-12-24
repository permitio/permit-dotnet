using System.Text;
using System.Text.RegularExpressions;

namespace PermitSDK.Internal;

/// <summary>The server of an operation.</summary>
internal enum Target
{
    /// <summary>The Permit API.</summary>
    Api,

    /// <summary>
    /// The PDP. The client refuses more keys in its paths than in those of the API.
    /// </summary>
    Pdp,
}

/// <summary>An operation of the API or the PDP.</summary>
/// <param name="Operation">The method that a customer calls, such as <c>Users.GetAsync</c>.</param>
/// <param name="Target">The server.</param>
/// <param name="Method">The HTTP method.</param>
/// <param name="Template">The path with a placeholder for each key.</param>
/// <param name="Retry">When the request can be sent again.</param>
internal sealed partial record Route(
    string Operation,
    Target Target,
    HttpMethod Method,
    string Template,
    Retry Retry
)
{
    /// <summary>The route of the PDP that takes the same request, or null without one.</summary>
    public Route? OnPdp { get; init; }

    /// <summary>The largest page that the API returns, or null without pages.</summary>
    public int? PageLimit { get; init; }

    /// <summary>Whether the PDP container serves it, and the cloud PDP does not.</summary>
    public bool IsContainerOnly { get; init; }

    /// <summary>
    /// Whether the PDP has the API do the work, which then takes as long as a call to the API.
    /// </summary>
    public bool IsDoneByApi =>
        Target == Target.Api || Template.StartsWith("/facts/", StringComparison.Ordinal);

    /// <summary>
    /// Whether the path starts with the project and the environment of the client. The other paths
    /// with these two keys name an object, such as an environment to delete.
    /// </summary>
    public bool IsInScope => Template.Contains("/{proj_id}/{env_id}/", StringComparison.Ordinal);

    /// <summary>Returns the path with each key encoded as one segment.</summary>
    /// <exception cref="ArgumentException">
    /// A key could reach another route or object. The message names the placeholder, not the key.
    /// </exception>
    public string Path(params ReadOnlySpan<string?> keys)
    {
        var path = new StringBuilder();
        var next = 0;
        foreach (var segment in Template.Split('/').Skip(1))
        {
            path.Append('/');
            if (segment is not ['{', ..])
            {
                path.Append(segment);
                continue;
            }
            if (next == keys.Length)
            {
                throw WrongKeyCount(keys.Length);
            }
            var key = keys[next++];
            var problem = ProblemOf(key, Target);
            if (problem is not null)
            {
                throw new ArgumentException($"{Operation}: {segment[1..^1]} {problem}");
            }
            path.Append(PercentEncoder.Encode(key!));
        }
        return next == keys.Length ? path.ToString() : throw WrongKeyCount(keys.Length);
    }

    /// <summary>
    /// Returns why a key is not safe in the path of a server, as the end of a sentence and without
    /// the key, or null if it is safe.
    /// </summary>
    public static string? ProblemOf(string? key, Target target)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return "is null, empty or blank";
        }
        if (key.Contains('/', StringComparison.Ordinal))
        {
            return "holds a slash, which servers read as the end of the key";
        }
        // Some servers read a backslash as a slash.
        if (key.Split('\\').Any(part => part is "." or ".."))
        {
            return "has a dot segment, which means another path";
        }
        if (key.Any(char.IsControl))
        {
            return "holds a control character";
        }
        if (PercentEncoder.Encode(key) is null)
        {
            return "is not valid Unicode text";
        }
        return target == Target.Pdp ? ProblemForPdp(key) : null;
    }

    private static string? ProblemForPdp(string key)
    {
        const string Why = ", which this client does not send";
        if (key.AsSpan().ContainsAny('\\', '?', '#'))
        {
            return "holds one of \\ ? #" + Why;
        }
        if (Escape().IsMatch(key))
        {
            return "holds a percent escape such as %2F" + Why;
        }
        return key[^1] == ';' ? "ends with a semicolon" + Why : null;
    }

    private InvalidOperationException WrongKeyCount(int count) =>
        new($"{Operation}: {count} keys do not fill the path {Template}");

    [GeneratedRegex("%[0-9A-Fa-f]{2}")]
    private static partial Regex Escape();
}
