using System.Buffers;
using System.Net;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

public class RedactionTests
{
    private const string Key = "canary-canary-canary";
    private static readonly Redactor Redactor = new(new ApiKey(Key));

    public static TheoryData<string> KeysThatNoHeaderCanHold =>
        [
            "canary key",
            " canary",
            "canary\n",
            "canary\r\nX-Header: 1",
            "canary\t",
            "canary\0",
            "canary\u007f",
            "canary\u00e9",
            "canary\ud800",
        ];

    /// <summary>
    /// Keys that a header can hold and that JSON, addresses or .NET write in another way.
    /// </summary>
    public static TheoryData<string> UnusualKeys =>
        [
            "canary\"canary",
            "\"canary-canary\"",
            "canary\\canary",
            "canary'<canary>&+",
            "canary/canary%2F=",
            "canary,canary;canary",
        ];

    [Theory]
    [MemberData(nameof(KeysThatNoHeaderCanHold))]
    public void Refuses_a_key_that_no_header_can_hold_without_quoting_it(string key)
    {
        var error = Assert.Throws<ArgumentException>("options.ApiKey", () =>
            new Permit(new PermitClientOptions { ApiKey = key })
        );
        Assert.Null(error.InnerException);
        Assert.DoesNotContain("canary", error.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(UnusualKeys))]
    public async Task Sends_an_unusual_key_and_shows_it_nowhere(string key)
    {
        await using var server = await RoutingServer.StartAsync(["/users/{user_id}"]);
        var endpoint = Endpoint.Pdp(server.Url, new ApiKey(key));
        using var client = new HttpMessageInvoker(new SocketsHttpHandler { UseProxy = false });
        using var request = endpoint.Request(TestRoutes.GetUserFromPdp, new Query(), "anna");
        using (await client.SendAsync(request, TestContext.Current.CancellationToken)) { }
        Assert.Equal($"Bearer {key}", server.Last.Authorization);
        Assert.Equal("Users.GetAsync", $"{request}");

        var texts = new[]
        {
            key,
            JsonSerializer.Serialize(key),
            PythonJson(key),
            Uri.EscapeDataString(key),
        };
        foreach (var text in texts)
        {
            Assert.DoesNotContain("canary", endpoint.Redactor.Clean($"a {text} b"));
        }
    }

    /// <summary>
    /// Servers write a secret into an error in many ways, and each one encodes other characters.
    /// </summary>
    [Theory]
    [InlineData("MadeUpPassword1")]
    [InlineData("Zo\u00eb+made+up+2024")]
    [InlineData("made&up+word<1>")]
    [InlineData("made/up+word==")]
    [InlineData("made up(word)!1")]
    [InlineData("it's \"made\" up")]
    [InlineData("back\\slash\\+\u00fc")]
    [InlineData("100%made%41up")]
    [InlineData("made\nup\t\ud83d\ude00\u05e9")]
    public void Hides_a_secret_in_each_form_that_a_server_writes(string secret)
    {
        var redactor = Redactor.With([secret]);
        string[] forms =
        [
            secret,
            PythonJson(secret),
            GoJson(secret),
            PythonJson(secret).Replace("/", "\\/", StringComparison.Ordinal),
            JsonEncodedText.Encode(secret).ToString(),
            JsonEncodedText.Encode(secret, JavaScriptEncoder.UnsafeRelaxedJsonEscaping).ToString(),
            Uri.EscapeDataString(secret),
            Uri.EscapeDataString(secret).ToLowerInvariant(),
            Percent(secret, "_.-~/"),
            Percent(secret, "-_.!~*'()"),
            Percent(secret, "_.-~ ").Replace(' ', '+'),
            WebUtility.HtmlEncode(secret),
        ];
        Assert.All(forms, form => Assert.Equal("a [REDACTED]", redactor.Clean($"a {form}")));
    }

    [Theory]
    [InlineData("a\bb\fc\rd", "a\\bb\\fc\\rd")]
    [InlineData("\u00eb1", "\\U00EB1")]
    [InlineData(@"b\\", @"b\\\\")]
    public void Hides_a_secret_in_a_rare_form(string secret, string form) =>
        Assert.Equal("a [REDACTED]", Redactor.With([secret]).Clean($"a {form}"));

    [Theory]
    [InlineData("abcdefgh", "efghijkl", "x abcdefghijkl y", "x [REDACTED] y")]
    [InlineData("-m", "made-up-word", "x-made-up-word y", "x[REDACTED] y")]
    [InlineData("made", "made-up-word", "made-up-word y", "[REDACTED] y")]
    [InlineData("made-up-word", "made", "made-up-word y", "[REDACTED] y")]
    [InlineData("b ", "b++", "x b++", "x [REDACTED]")]
    public void Hides_all_of_two_secrets_that_share_a_part(
        string one,
        string two,
        string text,
        string expected
    ) => Assert.Equal(expected, Redactor.With([one, two]).Clean(text));

    /// <summary>The finder borrows an array, and other code can leave any number in it.</summary>
    [Fact]
    public void Hides_a_secret_after_other_code_used_the_shared_array()
    {
        // In \" the backslash can end the first secret, and the whole form the second one.
        var finder = new SecretFinder(["a\\", "b\""]);
        foreach (var old in new[] { -1, int.MinValue, 0, int.MaxValue })
        {
            var array = ArrayPool<int>.Shared.Rent(1);
            Array.Fill(array, old);
            ArrayPool<int>.Shared.Return(array);
            Assert.Equal("x !", finder.Replace("x b\\\"", "!"));
        }
    }

    /// <summary>
    /// Each character has a form of its own, and what stands around a secret looks like a part of
    /// a form.
    /// </summary>
    [Fact]
    public void Hides_a_secret_with_any_form_of_each_character()
    {
        const int Seed = 20261224;
        var random = new Random(Seed);
        string[] characters =
        [
            "a",
            "B",
            "4",
            "1",
            "u",
            "n",
            "%",
            "\\",
            "+",
            " ",
            "&",
            ";",
            "#",
            "\"",
            "'",
            "/",
            "<",
            "\n",
            "\t",
            "\u00eb",
            "\u05e9",
            "\u20ac",
            "\ud83d\ude00",
        ];
        string[] neighbours = ["", "|", "%", "%4", "\\", "\\u", "\\u00", "&", "&#", "+", "\ud83d"];
        for (var i = 0; i < 20_000; i++)
        {
            var secret = random.GetItems(characters, random.Next(1, 9));
            var form = string.Concat(secret.Select(character => AnyFormOf(character, random)));
            var before = random.GetItems(neighbours, 1)[0];
            var after = random.GetItems(neighbours, 1)[0];
            var text = $"{before}{form}{after}";
            var replaced = new SecretFinder([string.Concat(secret)]).Replace(text, "[X]");
            Assert.True(replaced.Contains("[X]", StringComparison.Ordinal), text);

            // No neighbour has the first or the last character of this one.
            text = $"{before}{AnyFormOf("k", random)}{form}{AnyFormOf("z", random)}{after}";
            replaced = new SecretFinder([$"k{string.Concat(secret)}z"]).Replace(text, "[X]");
            // A backslash before the first character can belong to it.
            Assert.True(
                replaced == $"{before}[X]{after}"
                    || replaced == $"{before.TrimEnd('\\')}[X]{after}",
                text
            );
        }
    }

    [Theory]
    [InlineData("made-up-word", "made-up-ward made up word m\\ade-up-wor madeup-word")]
    [InlineData("a+b", "a%2Cb a\\u002cb a&amp;b a\\+c ab")]
    [InlineData("\u00eb1", "e1 \\u00ec1 %C3%AC1 %C31 \\u00eb")]
    [InlineData("a b", "a&#0;b a&#xd83d;b a&#1114112;b a\\ud83db a%FF%FFb a%ED%A0%BDb \\ % &")]
    public void Keeps_a_text_that_only_looks_like_a_secret(string secret, string text) =>
        Assert.Equal(text, Redactor.With([secret]).Clean(text));

    /// <summary>
    /// One backslash and two can both stand for one of the secret, so there are a million ways to
    /// read this text. The memory shows whether each of them is followed.
    /// </summary>
    [Fact]
    public void Does_not_follow_each_way_to_read_a_row_of_backslashes()
    {
        var text = new string('\\', 30);
        var finder = new SecretFinder([$"z{text}"]);
        var before = GC.GetAllocatedBytesForCurrentThread();
        Assert.Equal(text, finder.Replace(text, "[X]"));
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 1_000_000);
    }

    /// <summary>
    /// Right after the four places of this text start 2, 2, 1 and 0 ends of the secret. Each place
    /// takes a step for each of these ends, and one more, so the search needs 9.
    /// </summary>
    [Theory]
    [InlineData(9, "aaaa")]
    [InlineData(8, "[X]")]
    public void Hides_a_whole_text_that_needs_too_many_steps(int mostSteps, string expected) =>
        Assert.Equal(expected, new SecretFinder(["zaa"], mostSteps).Replace("aaaa", "[X]"));

    [Fact]
    public void Hides_each_of_several_secrets_with_the_same_end()
    {
        var finder = new SecretFinder(["red-end", "bred-end", "-end", "blue-end"]);
        Assert.Equal(
            "! ! ! gray! -en",
            finder.Replace("red-end bred-end blue-end gray-end -en", "!")
        );
    }

    [Fact]
    public void A_key_does_not_print()
    {
        var key = new ApiKey(Key);
        Assert.Equal("[REDACTED]", $"{key}");
        Assert.Equal("{}", JsonSerializer.Serialize(key));
        Assert.Equal(Key, key.Reveal());
    }

    [Fact]
    public void Options_never_show_the_key()
    {
        var options = new PermitClientOptions
        {
            ApiKey = Key,
            PdpUrl = new Uri("http://pdp:7000"),
            ConfigureHandler = handler => handler.UseProxy = false,
        };
        using var stream = new MemoryStream();
        new DataContractSerializer(typeof(PermitClientOptions)).WriteObject(stream, options);
        var xml = Encoding.UTF8.GetString(stream.ToArray());
        Assert.DoesNotContain("canary", $"{options}", StringComparison.Ordinal);
        Assert.DoesNotContain("canary", xml, StringComparison.Ordinal);
        Assert.Equal(
            [
                "ApiUrl",
                "PdpUrl",
                "Timeout",
                "ApiTimeout",
                "PdpTimeout",
                "MaxRetries",
                "Project",
                "Environment",
                "FactsViaPdp",
                "WaitForSync",
                "SyncPolicy",
                "DefaultTenant",
                "Context",
            ],
            JsonSerializer.SerializeToElement(options).EnumerateObject().Select(o => o.Name)
        );
    }

    [Fact]
    public void Options_can_be_read_from_json()
    {
        var json = $$"""{"ApiKey":"{{Key}}","PdpUrl":"http://pdp:7000"}""";
        var options = JsonSerializer.Deserialize<PermitClientOptions>(json)!;
        Assert.Equal((Key, new Uri("http://pdp:7000")), (options.ApiKey, options.PdpUrl));
    }

    [Theory]
    [InlineData("bad key canary-canary-canary!", "bad key [REDACTED]!")]
    [InlineData("CANARY-canary-canary", "[REDACTED]")]
    [InlineData("another permit_key_AbC-1_2 here", "another [REDACTED] here")]
    [InlineData("Authorization: Bearer abc.def then", "Authorization: [REDACTED] then")]
    [InlineData("authorization=abc, then", "authorization=[REDACTED], then")]
    [InlineData("AUTHORIZATION: Basic dXNlcjpw then", "AUTHORIZATION: [REDACTED] then")]
    [InlineData("Authorization: Token abc.def then", "Authorization: [REDACTED] then")]
    [InlineData("authorization=Api-Key abc then", "authorization=[REDACTED] then")]
    [InlineData("Proxy-Authorization: Negotiate YII= then", "Proxy-Authorization: [REDACTED] then")]
    [InlineData("Authorization: a4-b k=x/y, h=a;b,s=c then", "Authorization: [REDACTED] then")]
    [InlineData("Authorization: Digest u=\"a, b\", r=\"c\" then", "Authorization: [REDACTED] then")]
    [InlineData("Authorization: a u=\"a\\\"b\", r=\"c\" then", "Authorization: [REDACTED] then")]
    [InlineData("Authorization: a u=\"a\\\\\", r=\"c\" then", "Authorization: [REDACTED] then")]
    [InlineData("authorization: a=b, then", "authorization: [REDACTED], then")]
    [InlineData("Authorization: Digest u=\"ann, r=c", "Authorization: [REDACTED]")]
    [InlineData(
        """{"authorization": "Digest u=\"a b\", r=\"c\"", "d": "e"}""",
        """{"authorization": "[REDACTED]", "d": "e"}"""
    )]
    [InlineData("""{"authorization": ["Basic dXN"]}""", """{"authorization": ["[REDACTED]"]}""")]
    [InlineData("{'authorization': 'Basic dXN'}", "{'authorization': '[REDACTED]'}")]
    [InlineData("Authorization: canary-canary-canary-more", "Authorization: [REDACTED]")]
    [InlineData("invalid value Bearer abc then", "invalid value Bearer [REDACTED] then")]
    [InlineData("to 'http://ann:word@proxy:80/' failed", "to 'http://[REDACTED]@proxy:80/' failed")]
    [InlineData("to http://ann:word@proxy failed", "to http://[REDACTED]@proxy failed")]
    [InlineData("socks5://ann@[::1]:80/", "socks5://[REDACTED]@[::1]:80/")]
    [InlineData("http://:word@proxy/ and mail a@b.c", "http://[REDACTED]@proxy/ and mail a@b.c")]
    [InlineData("http://ann:w@r:d%40@proxy/a@b", "http://[REDACTED]@proxy/a@b")]
    [InlineData("http://ann:w@r d'\"@proxy/a@b", "http://[REDACTED]@proxy/a@b")]
    [InlineData("http://ann:w r@d@ @proxy/ failed", "http://[REDACTED]@proxy/ failed")]
    [InlineData("http://ann:w@@r d@e f@proxy failed", "http://[REDACTED]@proxy failed")]
    [InlineData("http://a:b@c/ https://d:e@f/", "http://[REDACTED]@c/ https://[REDACTED]@f/")]
    [InlineData("http://proxy:80/ refused a@b.c", "http://proxy:80/ refused a@b.c")]
    [InlineData("http://proxy:80 refused a@b.c", "http://proxy:80 refused a@b.c")]
    [InlineData("http://api/users/a@b.c?to=d@e", "http://api/users/a@b.c?to=d@e")]
    [InlineData("http://api?user=a@b.c/d", "http://api?user=a@b.c/d")]
    [InlineData("http://api#a@b.c/d", "http://api#a@b.c/d")]
    [InlineData("a@b.c was not found", "a@b.c was not found")]
    [InlineData("the token is not valid", "the token is not valid")]
    [InlineData("basic access was denied", "basic access was denied")]
    [InlineData("user anna was not found", "user anna was not found")]
    public void Replaces_credentials_in_text(string text, string expected)
    {
        Assert.Equal(expected, Redactor.Clean(text));
        Assert.Equal(expected, Redactor.Clean(expected));
    }

    [Fact]
    public void Keeps_text_that_contains_a_placeholder_key()
    {
        var redactor = new Redactor(new ApiKey("test"));
        Assert.Equal("the latest contest", redactor.Clean("the latest contest"));
        redactor = new Redactor(new ApiKey("8letters"));
        Assert.Equal("a [REDACTED] b", redactor.Clean("a 8letters b"));
    }

    [Fact]
    public void Keeps_text_on_one_line() =>
        Assert.Equal("a b c d", Redactor.Clean("a\r\nb\u2028c\0d\n"));

    [Fact]
    public void Cuts_long_text_after_replacing_credentials()
    {
        var text = Redactor.Clean(new string('x', 1010) + Key + new string('y', 100));
        Assert.Equal(new string('x', 1010) + "[REDACTED]y...", text);
        var pairs = Redactor.Clean(
            new string('x', 1020) + string.Concat(Enumerable.Repeat("\ud83d\ude00", 5))
        );
        Assert.Equal(new string('x', 1020) + "...", pairs);
        Assert.Equal(1024, Redactor.Clean(new string('x', 1024)).Length);
    }

    [Theory]
    [InlineData("{\"K\": [\"xKx\", {\"a\": \"K\"}]}", "{\"C\":[\"xCx\",{\"a\":\"C\"}]}")]
    [InlineData("{\"Authorization\": {\"a\": 1}, \"b\": 2}", "{\"Authorization\":\"C\",\"b\":2}")]
    [InlineData("{\"HTTP_AUTHORIZATION \": \"a\"}", "{\"HTTP_AUTHORIZATION\":\"C\"}")]
    [InlineData("[1, 1.50, 1e400, true, null, \"a\\nb\"]", "[1,1.50,1e400,true,null,\"a b\"]")]
    [InlineData("[\"\\ud800\", {\"\\ud800\": 1, \"a\": 2}]", "[null,{\"a\":2}]")]
    [InlineData("{\"a\": 1, \"a\": 2}", "{\"a\":1,\"a\":2}")]
    public void Replaces_credentials_in_json(string json, string expected)
    {
        var value = JsonElement.Parse(json.Replace("K", Key, StringComparison.Ordinal));
        expected = expected.Replace("C", "[REDACTED]", StringComparison.Ordinal);
        Assert.Equal(expected, Redactor.Clean(value).GetRawText());
    }

    [Fact]
    public void Replaces_a_number_that_is_a_key()
    {
        var redactor = new Redactor(new ApiKey("1234567890"));
        var value = redactor.Clean(JsonElement.Parse("[1234567890, 123]"));
        Assert.Equal("""["[REDACTED]",123]""", value.GetRawText());
    }

    [Fact]
    public void Limits_json()
    {
        var many = "[" + string.Join(',', Enumerable.Repeat("{\"a\":[]}", 100_000)) + "]";
        Assert.InRange(Redactor.Clean(JsonElement.Parse(many)).GetRawText().Length, 60_000, 66_000);

        var options = new JsonDocumentOptions { MaxDepth = 200 };
        var deep = JsonElement.Parse(new string('[', 150) + new string(']', 150), options);
        Assert.Equal(
            new string('[', 50) + "\"...\"" + new string(']', 50),
            Redactor.Clean(deep).GetRawText()
        );
    }

    [Fact]
    public void An_inner_exception_may_not_hold_a_credential()
    {
        Assert.True(Redactor.IsSafe(new IOException("a", new IOException("b"))));
        Assert.True(Redactor.IsSafe(new IOException("to http://proxy:80/")));
        Assert.False(Redactor.IsSafe(new IOException("to http://ann:word@proxy:80/")));
        Assert.False(Redactor.IsSafe(new IOException($"Bearer {Key}")));
        Assert.False(Redactor.IsSafe(new IOException("a", new IOException(Key))));
        Assert.False(
            Redactor.IsSafe(new AggregateException(new IOException(), new IOException(Key)))
        );
        Assert.False(Redactor.IsSafe(new IOException("a") { Data = { ["request"] = Key } }));
        Assert.False(Redactor.IsSafe(new IOException("a") { Data = { [Key] = null } }));
        // ToString() prints no Data, so each inner exception must be looked at.
        var second = new IOException("b") { Data = { ["request"] = Key } };
        var several = new AggregateException(new IOException("a"), second);
        Assert.False(Redactor.IsSafe(several));
        Assert.False(Redactor.IsSafe(new IOException("c", several)));
        Assert.True(Redactor.IsSafe(new AggregateException(new IOException(), new IOException())));
        Assert.False(Redactor.IsSafe(new Unusual(Key, "failed")));
        Assert.False(Redactor.IsSafe(new Unusual("failed", Key)));
    }

    /// <summary>Returns a character as it is or in one of the forms of servers.</summary>
    private static string AnyFormOf(string character, Random random)
    {
        var escaped = string.Concat(character.Select(c => $"\\u{(int)c:x4}"));
        string[] forms =
        [
            character,
            escaped,
            escaped.ToUpperInvariant().Replace("\\U", "\\u", StringComparison.Ordinal),
            Percent(character, ""),
            Percent(character, "").ToLowerInvariant(),
            WebUtility.HtmlEncode(character),
            $"&#{char.ConvertToUtf32(character, 0)};",
            character switch
            {
                " " => "+",
                "\n" => "\\n",
                "\t" => "\\t",
                "%" or "\\" or "+" or "&" or ";" or "#" or "\"" or "'" or "/" or "<" =>
                    $"\\{character}",
                _ => character,
            },
        ];
        return random.GetItems(forms, 1)[0];
    }

    /// <summary>Returns a text as Python writes it into JSON, without the quotes.</summary>
    private static string PythonJson(string text) => JsonWith(text, c => c > '~');

    /// <summary>Returns a text as Go writes it into JSON, without the quotes.</summary>
    private static string GoJson(string text) => JsonWith(text, c => c is '&' or '<' or '>');

    private static string JsonWith(string text, Func<char, bool> isEscaped) =>
        string.Concat(
            text.Select(c =>
                c switch
                {
                    '"' or '\\' => $"\\{c}",
                    '\n' => "\\n",
                    '\t' => "\\t",
                    _ => isEscaped(c) ? $"\\u{(int)c:x4}" : $"{c}",
                }
            )
        );

    /// <summary>
    /// Percent-encodes each byte of a text that is not a letter, a digit or safe.
    /// </summary>
    private static string Percent(string text, string safe) =>
        string.Concat(
            Encoding
                .UTF8.GetBytes(text)
                .Select(part =>
                    char.IsAsciiLetterOrDigit((char)part) || safe.Contains((char)part)
                        ? $"{(char)part}"
                        : $"%{part:X2}"
                )
        );

    private sealed class Unusual(string message, string text) : Exception(message)
    {
        public override string ToString() => text;
    }
}
