using System.Diagnostics;
using System.Text.Json;
using PermitSDK;
using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>Errors with a long text, many texts or many secrets are cleaned quickly.</summary>
/// <remarks>
/// A search that starts again for each secret, each place or each way to read a text takes longer
/// than the limit. The tests measure real time. With coverage the search is many times slower, most
/// of all while other tests search too. So this collection is not parallel, and xunit runs it when
/// no other test does.
/// </remarks>
[CollectionDefinition(nameof(SpeedTests), DisableParallelization = true)]
[Collection(nameof(SpeedTests))]
public class SpeedTests
{
    private const int LargestError = 1 << 20;
    private const string Key = "canary-canary-canary";
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(15);
    private static readonly Redactor Redactor = new(new ApiKey(Key));

    /// <summary>A call can send many settings, and a server can repeat all of them.</summary>
    [Fact]
    public void Finds_many_secrets_in_a_short_time()
    {
        var secrets = Enumerable.Range(0, 10_000).Select(i => $"made-up-setting-{i}").ToList();
        var watch = Stopwatch.StartNew();
        var found = new SecretFinder(secrets).Replace(string.Join(',', secrets), "!");
        Assert.Equal(string.Join(',', secrets.Select(_ => "!")), found);
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Limit);
    }

    /// <summary>The time must not grow with the number of secrets that have the same end.</summary>
    [Fact]
    public void Finds_no_secret_among_many_with_the_same_end_in_a_short_time()
    {
        const string End = "/invoices/lines";
        var secrets = Enumerable.Range(0, 20_000).Select(i => $"customer-{i}{End}");
        var text = string.Concat(Enumerable.Repeat(End, LargestError / End.Length));
        var watch = Stopwatch.StartNew();
        Assert.Equal(text, new SecretFinder(secrets).Replace(text, "[X]"));
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Limit);
    }

    /// <summary>The time must not grow with the number of characters before a common end.</summary>
    [Fact]
    public void Finds_no_secret_among_many_with_another_character_before_the_end_in_a_short_time()
    {
        const int FirstChinese = 0x3400;
        var secrets = Enumerable.Range(FirstChinese, 40_000).Select(i => $"{(char)i}a");
        var text = new string('a', LargestError);
        var watch = Stopwatch.StartNew();
        Assert.Equal(text, new SecretFinder(secrets).Replace(text, "[X]"));
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Limit);
    }

    /// <summary>
    /// A text that repeats a part of a very long secret has too many ends of it to follow them all.
    /// </summary>
    [Theory]
    [InlineData("/")]
    [InlineData("\\")]
    public void Hides_a_whole_text_with_too_many_ends_in_a_short_time(string part)
    {
        var secret = "z" + string.Concat(Enumerable.Repeat(part, 5_000));
        var text = string.Concat(Enumerable.Repeat(part, LargestError));
        var watch = Stopwatch.StartNew();
        Assert.Equal("[X]", new SecretFinder([secret]).Replace(text, "[X]"));
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Limit);
    }

    /// <summary>
    /// The largest error that the client reads can repeat almost the whole secret at every place.
    /// </summary>
    [Theory]
    [InlineData("a", 30, "a", LargestError)]
    [InlineData("\\", 30, "\\", LargestError)]
    [InlineData("%25", 10, "%25", LargestError)]
    [InlineData(" +", 15, "+", LargestError)]
    [InlineData("made-up-", 10, "made-up-", LargestError)]
    [InlineData("\\", 6_000, "\\", 6_000)]
    public void Finds_no_secret_in_a_long_text_in_a_short_time(
        string part,
        int count,
        string near,
        int length
    )
    {
        // The search starts at the end of a secret, so only the second one is found almost whole.
        var parts = string.Concat(Enumerable.Repeat(part, count));
        var text = string.Concat(Enumerable.Repeat(near, length / near.Length));
        var watch = Stopwatch.StartNew();
        Assert.Equal(text, new SecretFinder([$"{parts}z", $"z{parts}"]).Replace(text, "[X]"));
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Limit);
    }

    /// <summary>A pattern that goes back over the text again and again would need hours.</summary>
    [Theory]
    [InlineData("bearer", " ", "")]
    [InlineData("authorization", " ", "x")]
    [InlineData("authorization:", " ", "")]
    [InlineData("authorization:", "'", ",")]
    [InlineData("authorization: token", " ", ",")]
    [InlineData("authorization: ", "a", "")]
    [InlineData("authorization: a=", "\"", "")]
    [InlineData("authorization: a=\"", "a", "")]
    [InlineData("authorization: a=\"", "\\", "")]
    [InlineData("authorization: a=\"", "\\\"", "")]
    [InlineData("authorization: a=b", " ", "")]
    [InlineData("authorization: a=b", ",", "")]
    [InlineData("authorization: a=b", ", a=b", "")]
    [InlineData("", "authorization: a=\"", "")]
    [InlineData("", "authorization: a a", "")]
    [InlineData("", "bearer ", "")]
    [InlineData("", "authorization: ", "")]
    [InlineData("", "authorization ", "x")]
    [InlineData("", "\n", "")]
    [InlineData("", "permit_key_", "")]
    [InlineData("", Key, "")]
    [InlineData("", "://", "")]
    [InlineData("://", "a", "@")]
    [InlineData("://", "@", "")]
    [InlineData("://", "a@", " ")]
    [InlineData("://", "@ ", "/")]
    [InlineData("://", "a ", "")]
    [InlineData("", "://a ", "@b/")]
    [InlineData("", "://a b@c ", "")]
    public void Cleans_a_hostile_text_in_a_short_time(string start, string middle, string end)
    {
        var text =
            start + string.Concat(Enumerable.Repeat(middle, 1_000_000 / middle.Length)) + end;
        var json = JsonSerializer.Serialize(new Dictionary<string, string> { [text] = text });
        var watch = Stopwatch.StartNew();
        Assert.InRange(Redactor.Clean(text).Length, 0, 1024);
        Assert.InRange(Redactor.Clean(JsonElement.Parse(json)).GetRawText().Length, 0, 13_000);
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Limit);
    }

    /// <summary>It repeats almost the whole secret again and again.</summary>
    [Fact]
    public async Task The_largest_error_is_cleaned_in_a_short_time()
    {
        const string Part = "made-up-";
        var frame = """{"message":""}""".Length;
        var text = string.Concat(Enumerable.Repeat(Part, LargestError / Part.Length));
        var body = $$"""{"message":"{{text[..(LargestError - frame)]}}"}""";
        using var server = new RawServer(RawServer.Status(400, body));
        using var transport = Calls.To(server);
        var secret = "z" + string.Concat(Enumerable.Repeat(Part, 10));
        var watch = Stopwatch.StartNew();
        var error = await Assert.ThrowsAsync<PermitApiException>(() =>
            transport.SendAsync(Calls.Check with { Secrets = [secret] })
        );
        Assert.StartsWith("made-up-made-up-", error.Detail, StringComparison.Ordinal);
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Limit);
    }

    /// <summary>
    /// The time must not grow with the number of rules times the number of errors.
    /// </summary>
    [Fact]
    public async Task Hides_the_urls_of_many_rules_in_many_errors_in_a_short_time()
    {
        const int Rules = 4_000;
        var urls = Enumerable
            .Range(0, Rules)
            .Select(i => $"https://pay.example/v1/customers/{i}/invoices/{{invoice}}")
            .ToList();
        var create = new ProxyConfigCreate
        {
            Key = "stripe",
            Name = "Stripe",
            Secret = ProxyConfigSecret.Bearer("synthetic"),
            MappingRules =
            [
                .. urls.Select(url => new MappingRule
                {
                    Url = url,
                    HttpMethod = MappingRuleHttpMethod.Get,
                    Resource = "invoice",
                }),
            ],
        };
        var errors = urls.Select(
            (url, i) =>
                new
                {
                    loc = new object[] { "body", "mapping_rules", i, "url" },
                    msg = $"cannot use {url}",
                    type = "value_error",
                }
        );
        using var server = new RawServer(
            RawServer.Status(422, JsonSerializer.Serialize(new { detail = errors }))
        );
        using var permit = Calls.ClientOf(server);
        var watch = Stopwatch.StartNew();
        var error = await Assert.ThrowsAsync<PermitValidationException>(() =>
            permit.ProxyConfigs.CreateAsync(create, TestContext.Current.CancellationToken)
        );
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Limit);
        Assert.Equal(
            Enumerable.Repeat("cannot use [REDACTED]", Rules),
            error.Errors.Select(field => field.Message)
        );
    }
}
