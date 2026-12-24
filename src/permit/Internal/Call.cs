using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PermitSDK.Internal;

/// <summary>One operation with its values. The transport can send it several times.</summary>
/// <param name="Route">The operation.</param>
/// <param name="Keys">A key for each placeholder of the route, in order.</param>
internal sealed partial record Call(Route Route, params string?[] Keys)
{
    private static readonly TimeSpan LongestTaskWait = TimeSpan.FromMinutes(1);

    // A body has at most 200 levels in a value of the caller, and a few around it.
    private static readonly JsonDocumentOptions Deep = new() { MaxDepth = 256 };

    public Query Query { get; init; } = new();

    /// <summary>The JSON to send, or null for a request without a body.</summary>
    public byte[]? Body { get; init; }

    /// <summary>Headers for this call only. Their values are printable ASCII text.</summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } =
        new Dictionary<string, string>();

    /// <summary>What to send in place of the API key, such as an Elements token.</summary>
    public ApiKey? Token { get; init; }

    /// <summary>
    /// The credentials in the headers and the body, or null for one that is not set. No exception
    /// shows them, however short they are. For a user name and a password, give the password by
    /// itself too.
    /// </summary>
    public IReadOnlyCollection<string?> Secrets { get; init; } = [];

    /// <summary>
    /// Values that can hold a credential but are mostly ordinary text. No exception shows those of
    /// 8 characters or more. A shorter one stays: without each <c>1</c>, an error is garbled.
    /// </summary>
    public IReadOnlyCollection<string?> PossibleSecrets { get; init; } = [];

    /// <summary>
    /// How long the call asks the server to wait before it answers. It comes on top of the time
    /// limit. The header or the query parameter that asks for it is separate.
    /// </summary>
    public TimeSpan ServerWait { get; init; }

    /// <summary>Returns the call with a value as its JSON body.</summary>
    /// <param name="value">What to send. It is an argument of the public method.</param>
    /// <param name="write">Writes the value.</param>
    /// <param name="name">The name of the argument. The compiler fills it in.</param>
    /// <exception cref="ArgumentNullException">The value is null.</exception>
    /// <exception cref="ArgumentException">The value cannot be sent.</exception>
    public Call WithBody<T>(
        T value,
        JsonWrite<T> write,
        [CallerArgumentExpression(nameof(value))] string? name = null
    )
    {
        ArgumentNullException.ThrowIfNull(value, name);
        return this with { Body = PermitJson.Write(value, write) };
    }

    /// <summary>Returns the call with the items of a bulk call as its JSON body.</summary>
    /// <param name="items">What to send. It is an argument of the public method.</param>
    /// <param name="write">Writes the items.</param>
    /// <param name="name">The name of the argument. The compiler fills it in.</param>
    /// <exception cref="ArgumentNullException">The list is null.</exception>
    /// <exception cref="ArgumentException">
    /// The list is empty, or an item cannot be sent.
    /// </exception>
    public Call WithItems<T>(
        IReadOnlyList<T> items,
        JsonWrite<IReadOnlyList<T>> write,
        [CallerArgumentExpression(nameof(items))] string? name = null
    )
    {
        ArgumentNullException.ThrowIfNull(items, name);
        return items.Count > 0
            ? WithBody(items, write, name)
            : throw new ArgumentException("A bulk call needs at least one item.", name);
    }

    /// <summary>
    /// Returns the call of an operation that runs in a task, with a wait for that task.
    /// </summary>
    /// <param name="wait">
    /// How long the API waits before it answers. It is an argument of the public method.
    /// </param>
    /// <param name="name">The name of the argument. The compiler fills it in.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The wait is negative or longer than 60 seconds, the limit in the spec.
    /// </exception>
    public Call WithTaskWait(
        TimeSpan wait,
        [CallerArgumentExpression(nameof(wait))] string? name = null
    )
    {
        if (wait < TimeSpan.Zero || wait > LongestTaskWait)
        {
            throw new ArgumentOutOfRangeException(
                name,
                "The wait must be between zero and 60 seconds."
            );
        }
        var seconds = wait.TotalSeconds.ToString("0.#######", CultureInfo.InvariantCulture);
        return this with
        {
            Query = new Query(Query).Add("wait", wait == TimeSpan.Zero ? null : seconds),
            ServerWait = wait,
        };
    }

    /// <summary>
    /// Returns the call with the values of its body that can hold a credential as possible secrets:
    /// those in the settings and in the keys of a JWKS, and each URL and header. ToString() of the
    /// models hides them too.
    /// </summary>
    /// <param name="shownSetting">A setting that is a key, so an error may show it.</param>
    public Call WithPossibleSecrets(string? shownSetting = null) =>
        this with
        {
            PossibleSecrets =
            [
                .. TextsIn(JsonElement.Parse(Body, Deep), partsOf: null, shownSetting),
            ],
        };

    /// <summary>
    /// Returns what to hide of a text that can hold a credential: all of it and, of a URL, also
    /// the user name with the password, the password, the path, the query, the fragment, and what
    /// starts with the path. A server can repeat each of them, as it is or decoded.
    /// </summary>
    public static IEnumerable<string> PartsOf(string text)
    {
        string[] parts = [text, .. Url().Match(text).Groups.Values.Select(part => part.Value)];
        return parts.Union(parts.Select(Uri.UnescapeDataString));
    }

    /// <summary>
    /// Returns what to hide of the value of a header: all of it, and what follows its first word,
    /// which can be a scheme such as <c>ApiKey</c>.
    /// </summary>
    public static IEnumerable<string> PartsOfHeader(string value) =>
        [value, FirstWord().Replace(value, "")];

    /// <summary>Returns each text that no exception shows, apart from the API key.</summary>
    public IReadOnlyList<string> Hidden() =>
        [
            .. Secrets
                .Append(Token?.Reveal())
                .SelectMany(WithoutScheme)
                .Where(secret => !string.IsNullOrWhiteSpace(secret)),
            .. PossibleSecrets
                .SelectMany(WithoutScheme)
                .Where(secret =>
                    !string.IsNullOrWhiteSpace(secret) && secret.Length >= Redactor.MinKeyLength
                ),
        ];

    /// <summary>Returns the texts to hide in a JSON value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="partsOf">What to hide of each text in it, or null if it shows them.</param>
    /// <param name="shown">The name of a setting that stays visible, if there is one.</param>
    private static IEnumerable<string> TextsIn(
        JsonElement value,
        Func<string, IEnumerable<string>>? partsOf,
        string? shown
    ) =>
        value.ValueKind switch
        {
            JsonValueKind.Object => value
                .EnumerateObject()
                .Where(member => partsOf is null || member.Name != shown)
                .SelectMany(member =>
                    TextsIn(
                        member.Value,
                        partsOf ?? RuleFor(member.Name),
                        // Below a setting, the same name can stand for anything.
                        partsOf is null
                            ? shown
                            : null
                    )
                ),
            JsonValueKind.Array => value
                .EnumerateArray()
                .SelectMany(item => TextsIn(item, partsOf, shown: null)),
            JsonValueKind.String when partsOf is not null => partsOf(value.GetString()!),
            JsonValueKind.Number when partsOf is not null => [value.GetRawText()],
            _ => [],
        };

    private static Func<string, IEnumerable<string>>? RuleFor(string name) =>
        name switch
        {
            "settings" or "keys" or "url" => PartsOf,
            "headers" => value => PartsOf(value).Concat(PartsOfHeader(value)),
            _ => null,
        };

    /// <summary>Returns a value, and what follows a scheme such as <c>Bearer</c>.</summary>
    private static IEnumerable<string> WithoutScheme(string? value) =>
        value is null ? [] : [value, Scheme().Replace(value, "").Trim()];

    [GeneratedRegex(
        @"^\s*(?:bearer|basic|token)\s+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
    )]
    private static partial Regex Scheme();

    [GeneratedRegex(@"^\s*[\w-]+\s+")]
    private static partial Regex FirstWord();

    // A URL has a "://", or a "/" or "?" before any "#". Each group is a part to hide: the login
    // with the password, and the path with the query and the fragment. A login without a password
    // can be a key, so it is a part without its colon. The host is none, and neither is the first
    // word of "required? ask".
    [GeneratedRegex(
        """
        ^(?: [^/?#]*:// | (?=[^/?#]*[/?]) )
        (?: ( [^:/?#]* (?: :([^/?#]+) )? ) :? @ )?
        [^/?#]*
        ( ( ([^?#]*) (?: \?([^#]*) )? ) (?: \#([\s\S]*) )? )
        """,
        RegexOptions.IgnorePatternWhitespace
    )]
    private static partial Regex Url();
}
