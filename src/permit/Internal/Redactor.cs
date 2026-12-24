using System.Buffers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PermitSDK.Internal;

/// <summary>
/// Removes credentials from text that came from a reply or an exception. It finds the API key of
/// the client and the credentials of a call in each form that <see cref="SecretFinder"/> knows, any
/// other Permit API key, the value of an Authorization header, and the user name and password in an
/// address.
/// </summary>
internal sealed partial class Redactor
{
    /// <summary>The text that stands for a credential.</summary>
    public const string Marker = "[REDACTED]";

    /// <summary>
    /// The shortest text that is a credential without doubt. A shorter API key is a placeholder,
    /// and replacing it would garble other text.
    /// </summary>
    public const int MinKeyLength = 8;

    private const string Cut = "...";
    private const int MaxLength = 1024;
    private const int MaxJsonLength = 64_000;
    private const int MaxJsonDepth = 50;

    private readonly string[] secrets;
    private readonly SecretFinder finder;

    public Redactor(ApiKey apiKey)
        : this(apiKey.Reveal().Length < MinKeyLength ? [] : [apiKey.Reveal()]) { }

    private Redactor(string[] secrets)
    {
        this.secrets = secrets;
        // Clean searches the text on one line, where a line break is a space.
        var onOneLine = secrets
            .Select(secret => LineBreaks().Replace(secret, " "))
            .Where(secret => !string.IsNullOrWhiteSpace(secret));
        finder = new SecretFinder(secrets.Concat(onOneLine).Distinct());
    }

    /// <summary>
    /// Returns a redactor that also removes the credentials of a call, however short they are.
    /// </summary>
    public Redactor With(IEnumerable<string> more) => new([.. secrets, .. more]);

    /// <summary>
    /// Returns text on one line, without credentials and at most 1,024 characters long.
    /// </summary>
    public string Clean(string text) =>
        // The cut comes last, so that it cannot leave a part of a credential.
        Shorten(Redact(LineBreaks().Replace(text, " ")).Trim());

    /// <summary>Returns the first 1,024 characters of a text that is clean already.</summary>
    public static string Shorten(string cleaned)
    {
        if (cleaned.Length <= MaxLength)
        {
            return cleaned;
        }
        var end = MaxLength - Cut.Length;
        end -= char.IsHighSurrogate(cleaned[end - 1]) ? 1 : 0;
        return cleaned[..end] + Cut;
    }

    /// <summary>
    /// Returns a copy of a JSON value with each name and text in it cleaned. The end of a value
    /// with more than about 64,000 characters is left out. A list or object that is more than 50
    /// levels deep becomes the text "...".
    /// </summary>
    public JsonElement Clean(JsonElement value)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            Copy(value, writer, depth: 0);
        }
        return JsonElement.Parse(buffer.WrittenSpan);
    }

    /// <summary>
    /// Returns whether an exception can be the inner exception of a public one: no text of it or
    /// of its own inner exceptions holds a credential.
    /// </summary>
    public bool IsSafe(Exception failure)
    {
        if (!IsClean(failure.ToString()))
        {
            return false;
        }
        var data = failure.Data.Keys.Cast<object>().Concat(failure.Data.Values.Cast<object?>());
        if (!data.Append(failure.Message).All(text => IsClean($"{text}")))
        {
            return false;
        }
        return failure is AggregateException several
            ? several.InnerExceptions.All(IsSafe)
            : failure.InnerException is null || IsSafe(failure.InnerException);
    }

    private void Copy(JsonElement value, Utf8JsonWriter writer, int depth)
    {
        var isContainer = value.ValueKind is JsonValueKind.Object or JsonValueKind.Array;
        if (isContainer && depth == MaxJsonDepth)
        {
            writer.WriteStringValue(Cut);
        }
        else if (value.ValueKind == JsonValueKind.Object)
        {
            CopyMembers(value, writer, depth);
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            writer.WriteStartArray();
            foreach (var item in value.EnumerateArray().TakeWhile(_ => HasSpace(writer)))
            {
                Copy(item, writer, depth + 1);
            }
            writer.WriteEndArray();
        }
        else if (value.ValueKind == JsonValueKind.String)
        {
            writer.WriteStringValue(ErrorBody.Text(value) is { } text ? Clean(text) : null);
        }
        else if (IsClean(value.GetRawText()))
        {
            value.WriteTo(writer);
        }
        else
        {
            writer.WriteStringValue(Marker);
        }
    }

    private void CopyMembers(JsonElement value, Utf8JsonWriter writer, int depth)
    {
        writer.WriteStartObject();
        foreach (var member in value.EnumerateObject().TakeWhile(_ => HasSpace(writer)))
        {
            if (ErrorBody.NameOf(member) is not { } name)
            {
                continue;
            }
            writer.WritePropertyName(Clean(name));
            // In a text, the name and the value are together, and Clean finds this itself.
            if (AuthorizationName().IsMatch(name))
            {
                writer.WriteStringValue(Marker);
            }
            else
            {
                Copy(member.Value, writer, depth + 1);
            }
        }
        writer.WriteEndObject();
    }

    private static bool HasSpace(Utf8JsonWriter writer) =>
        writer.BytesCommitted + writer.BytesPending < MaxJsonLength;

    private bool IsClean(string text) => Redact(text) == text;

    private string Redact(string text)
    {
        text = finder.Replace(text, Marker);
        text = PermitKey().Replace(text, Marker);
        text = UserPart().Replace(text, $"://{Marker}@");
        // Only one of the two groups has a text.
        return Authorization().Replace(text, "$1$2" + Marker);
    }

    [GeneratedRegex(@"[\p{Cc}\p{Zl}\p{Zp}]+")]
    private static partial Regex LineBreaks();

    [GeneratedRegex("permit_key_[A-Za-z0-9_-]+")]
    private static partial Regex PermitKey();

    // The user part of an address ends at the last "@" before the path. .NET writes it as the
    // application gave it, also with a space. Without an "@" before the first space, the address
    // can end there, and the rest be text with an e-mail address. The second half then needs a
    // host and a path after the "@", as in each text of a Uri.
    [GeneratedRegex(@"://(?:[^/?#\s]*@(?:[^/?#]*@)?|[^/?#]*@(?=[^/\s@]*/))")]
    private static partial Regex UserPart();

    // The lookahead leaves the bracket of a marker to the last part, which replaces the marker. A
    // word before more text is a scheme. After it comes a token, or a list such as a="b", c=d. A
    // text in quotes can have \" in it. Inside JSON, the quotes around it are \" themselves.
    [GeneratedRegex(
        """
        (authorization["']?\s*[:=]\s*[\["']*(?!REDACTED\]))
            (?:[\w-]+\s+)?
            (?:(?:[\w-]+=(?:\\"[^"]*"?|"(?:[^"\\]|\\.)*"?|[^\s"',]+)(?:\s*,\s*(?=[\w-]+=))?)+
                | [^\s"',;]+)
        | (\bbearer\s+)(?:(?:bearer|basic)\s+)?[^\s"',;]+
        """,
        RegexOptions.IgnoreCase
            | RegexOptions.CultureInvariant
            | RegexOptions.IgnorePatternWhitespace
    )]
    private static partial Regex Authorization();

    [GeneratedRegex(
        @"authorization[^\p{L}\p{N}]*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
    )]
    private static partial Regex AuthorizationName();
}
