using System.Globalization;
using System.Text;
using System.Text.Json;
using PermitSDK.Api;
using PermitSDK.Internal;

namespace PermitTests;

public class SecretTests
{
    [Fact]
    public void A_secret_shows_only_when_asked()
    {
        var secret = new Secret("synthetic");
        Assert.Equal("synthetic", secret.Reveal());
        Assert.Equal("[REDACTED]", secret.ToString());
        Assert.Equal("{}", JsonSerializer.Serialize(secret));
    }

    [Fact]
    public void Secrets_are_equal_when_their_text_is()
    {
        var secret = new Secret("synthetic");
        Assert.Equal(secret, new Secret("synthetic"));
        Assert.Equal(secret.GetHashCode(), new Secret("synthetic").GetHashCode());
        Assert.NotEqual(secret, new Secret("Synthetic"));
        Assert.False(secret.Equals("synthetic"));
        Assert.Throws<ArgumentNullException>(() => new Secret(null!));
    }

    [Fact]
    public void A_proxy_config_gets_its_auth_mechanism_from_the_secret()
    {
        Assert.Equal(
            "{\"auth_mechanism\":\"Bearer\",\"secret\":\"token\"}",
            Write(new() { Secret = ProxyConfigSecret.Bearer("token") })
        );
        Assert.Equal(
            "{\"auth_mechanism\":\"Basic\",\"secret\":\"ann:pass:word\"}",
            Write(new() { Secret = ProxyConfigSecret.Basic("ann", "pass:word") })
        );
        var headers = new Dictionary<string, string> { ["x-key"] = "synthetic" };
        Assert.Equal(
            "{\"auth_mechanism\":\"Headers\",\"secret\":{\"x-key\":\"synthetic\"}}",
            Write(new() { Secret = ProxyConfigSecret.Headers(headers) })
        );
    }

    [Fact]
    public void A_secret_with_another_auth_mechanism_is_refused()
    {
        var update = new ProxyConfigUpdate { Secret = ProxyConfigSecret.Bearer("private") };
        Write(update with { AuthMechanism = AuthMechanism.Bearer });
        Assert.Equal(
            "{\"auth_mechanism\":\"added later\",\"secret\":\"private\"}",
            Write(update with { AuthMechanism = new AuthMechanism("added later") })
        );

        var other = update with { AuthMechanism = AuthMechanism.Basic };
        var error = Assert.Throws<ArgumentException>(() => Write(other));
        Assert.Equal(
            "The secret needs the auth mechanism Bearer, and Basic is set. Leave out the auth "
                + "mechanism, or give another secret.",
            error.Message
        );
        Assert.Throws<ArgumentException>(() => Write(update with { ClearAuthMechanism = true }));

        other = update with { AuthMechanism = AuthMechanism.Headers };
        error = Assert.Throws<ArgumentException>(() => Write(other));
        Assert.Contains("Bearer, and Headers is set.", error.Message, StringComparison.Ordinal);

        var headers = new Dictionary<string, string> { ["x-key"] = "synthetic" };
        other = other with { Secret = ProxyConfigSecret.Headers(headers) };
        Write(other);
        other = other with { AuthMechanism = AuthMechanism.Bearer };
        error = Assert.Throws<ArgumentException>(() => Write(other));
        Assert.Contains("Headers, and Bearer is set.", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_masked_secret_leaves_the_auth_mechanism_as_it_is()
    {
        const string Mask = "********";
        Assert.Equal(
            $"{{\"secret\":\"{Mask}\"}}",
            Write(new() { Secret = ProxyConfigSecret.Bearer(Mask) })
        );
    }

    [Fact]
    public void A_proxy_config_secret_is_read_as_a_text_or_as_headers()
    {
        var text = Read("\"ann:synthetic\"");
        Assert.Equal("ann:synthetic", text.RevealText());
        Assert.Null(text.RevealHeaders());
        // A text can be a token too, so it gives no auth mechanism.
        Assert.Equal("{\"secret\":\"ann:synthetic\"}", Write(new() { Secret = text }));

        var headers = Read("{\"x-key\": \"synthetic\"}");
        Assert.Null(headers.RevealText());
        Assert.Equal("synthetic", headers.RevealHeaders()!["x-key"]);
        Assert.Throws<JsonException>(() => Read("1"));
    }

    [Fact]
    public void Proxy_config_secrets_are_equal_when_the_credentials_are()
    {
        ProxyConfigSecret Headers(string value) =>
            ProxyConfigSecret.Headers(new Dictionary<string, string> { ["x-key"] = value });

        Assert.Equal(ProxyConfigSecret.Basic("ann", "a"), Read("\"ann:a\""));
        Assert.Equal(
            ProxyConfigSecret.Basic("ann", "a").GetHashCode(),
            Read("\"ann:a\"").GetHashCode()
        );
        Assert.Equal(Headers("a"), Headers("a"));
        Assert.Equal(Headers("a").GetHashCode(), Headers("a").GetHashCode());
        Assert.NotEqual(Headers("a"), Headers("b"));
        Assert.NotEqual(Headers("a"), ProxyConfigSecret.Bearer("a"));
        Assert.NotEqual(ProxyConfigSecret.Bearer("a"), Headers("a"));
        Assert.False(Headers("a").Equals("a"));
        Assert.Equal("[REDACTED]", Headers("a").ToString());
    }

    [Fact]
    public void A_proxy_config_secret_checks_its_parts()
    {
        Assert.Throws<ArgumentNullException>(() => ProxyConfigSecret.Bearer(null!));
        Assert.Throws<ArgumentNullException>(() => ProxyConfigSecret.Basic(null!, ""));
        Assert.Throws<ArgumentNullException>(() => ProxyConfigSecret.Basic("", null!));
        Assert.Throws<ArgumentNullException>("headers", () => ProxyConfigSecret.Headers(null!));
        var error = Assert.Throws<ArgumentException>(() => ProxyConfigSecret.Basic("a:b", "c"));
        Assert.Equal("username", error.ParamName);
    }

    [Fact]
    public void The_headers_of_a_secret_do_not_follow_their_source()
    {
        var source = new Dictionary<string, string> { ["x-key"] = "synthetic" };
        var secret = ProxyConfigSecret.Headers(source);
        source.Clear();
        Assert.Single(secret.RevealHeaders()!);
    }

    /// <summary>
    /// A request refuses a value that holds itself. A log line about it must not end the process.
    /// </summary>
    [Fact]
    public void The_text_of_a_model_is_cut_at_a_value_that_holds_itself()
    {
        var itself = new Dictionary<string, object?>();
        itself["allOf"] = new object[] { itself, itself };
        var update = new ConditionSetUpdate { Name = "Admins", Conditions = itself };
        var text = update.ToString();
        Assert.StartsWith(
            "ConditionSetUpdate { Conditions = {allOf: [{allOf: [",
            text,
            StringComparison.Ordinal
        );
        Assert.EndsWith("{allOf: [..., Name = Admins }", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_text_of_a_model_is_whole_after_a_value_that_was_cut()
    {
        var itself = new List<object?>();
        itself.Add(itself);
        List<string> list = ["a", "b"];
        var text = new ModelText("Model").Add("One", itself).Add("Two", list).ToString();
        Assert.EndsWith("[..., Two = [a, b] }", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_text_of_a_model_has_all_levels_that_a_request_can_have()
    {
        Assert.EndsWith($"{{a: 1{new('}', 200)} }}", TextOf(200), StringComparison.Ordinal);
        Assert.EndsWith("{a: ... }", TextOf(201), StringComparison.Ordinal);

        static string TextOf(int levels)
        {
            object value = 1;
            for (var level = 0; level < levels; level++)
            {
                value = new Dictionary<string, object?> { ["a"] = value };
            }
            var conditions = (Dictionary<string, object?>)value;
            return new ConditionSetUpdate { Conditions = conditions }.ToString();
        }
    }

    [Fact]
    public void The_text_of_a_model_has_json_null_and_what_a_request_clears()
    {
        var update = new ConditionSetUpdate
        {
            Conditions = new Dictionary<string, object?>
            {
                ["json"] = JsonElement.Parse("{\"a\": [1.10]}"),
                ["none"] = null,
                ["list"] = new object?[] { null, true },
            },
            ClearParentId = true,
        };
        Assert.Equal(
            "ConditionSetUpdate { Conditions = {json: {\"a\": [1.10]}, none: null, "
                + "list: [null, True]}, ClearParentId = True }",
            update.ToString()
        );
    }

    [Fact]
    public void The_text_of_a_model_is_one_line_in_every_culture()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fa-IR");
        var user = new UserRead
        {
            Key = "a\r\nforged\u2028line",
            CreatedAt = new DateTimeOffset(2026, 12, 22, 18, 33, 40, TimeSpan.Zero),
            Roles = [new UserRole { Role = "admin", Tenant = "default" }],
        };
        var text = user.ToString();
        Assert.Contains("Key = a  forged line, ", text, StringComparison.Ordinal);
        Assert.Contains(
            "CreatedAt = 2026-12-22T18:33:40.0000000+00:00",
            text,
            StringComparison.Ordinal
        );
        Assert.Contains(
            "Roles = [UserRole { Role = admin, Tenant = default }]",
            text,
            StringComparison.Ordinal
        );
        // A property that is null is left out.
        Assert.DoesNotContain("Email", text, StringComparison.Ordinal);
    }

    private static string Write(ProxyConfigUpdate update) =>
        Encoding.UTF8.GetString(PermitJson.Write(update, ProxyConfigUpdate.WriteJson));

    private static ProxyConfigSecret Read(string json) =>
        PermitJson.Read(Encoding.UTF8.GetBytes(json), ProxyConfigSecret.ReadJson);
}
