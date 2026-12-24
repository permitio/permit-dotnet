using System.Collections;
using System.Collections.Specialized;
using System.Dynamic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json.Linq;
using PermitSDK.Internal;

namespace PermitTests;

public class JsonWritingTests
{
    private const string NotUnicode =
        "has text that is not valid Unicode, such as half of a surrogate pair";

    private static readonly byte[] NotUtf8 = [(byte)'"', 0xff, (byte)'"'];

    [Fact]
    public void A_number_keeps_every_digit() =>
        AssertWritten(
            "{\"int\":1,\"above\":9007199254740993,\"ulong\":18446744073709551615,"
                + "\"decimal\":12.30,\"double\":0.1,\"float\":0.1,\"byte\":255}",
            new()
            {
                ["int"] = 1,
                ["above"] = 9007199254740993,
                ["ulong"] = ulong.MaxValue,
                ["decimal"] = 12.30m,
                ["double"] = 0.1,
                ["float"] = 0.1f,
                ["byte"] = byte.MaxValue,
            }
        );

    [Fact]
    public void Text_and_nested_values_stay_as_they_are() =>
        AssertWritten(
            "{\"none\":null,\"list\":[true,{\"a\":\"<b> & 'c' é \\uD83D\\uDE00\"}],\"empty\":{}}",
            new()
            {
                ["none"] = null,
                ["list"] = new List<object?>
                {
                    true,
                    new Dictionary<string, string> { ["a"] = "<b> & 'c' é 😀" },
                },
                ["empty"] = new Dictionary<string, object?>(),
            }
        );

    [Fact]
    public void Values_with_one_form_in_json_are_written()
    {
        dynamic expando = new ExpandoObject();
        expando.a = 1;
        AssertWritten(
            "{\"id\":\"6b2f5c0e-8a55-4f43-9d0c-2f6b3b9a1c11\","
                + "\"time\":\"2026-12-22T20:33:40+02:00\","
                + "\"array\":[1,2],\"expando\":{\"a\":1}}",
            new()
            {
                ["id"] = Guid.Parse("6b2f5c0e-8a55-4f43-9d0c-2f6b3b9a1c11"),
                ["time"] = new DateTimeOffset(2026, 12, 22, 20, 33, 40, TimeSpan.FromHours(2)),
                ["array"] = Enumerable.Range(1, 2).ToArray(),
                ["expando"] = expando,
            }
        );
    }

    [Fact]
    public void Json_values_are_written_as_they_are()
    {
        const string Json = "{\"n\":9007199254740993,\"d\":1.10,\"l\":[null,\"é\",false]}";
        AssertWritten(
            $"{{\"element\":{Json},\"node\":{Json},\"created\":{{\"a\":[1,\"b\",null]}}}}",
            new()
            {
                ["element"] = JsonElement.Parse(Json),
                ["node"] = JsonNode.Parse(Json),
                ["created"] = new JsonObject { ["a"] = new JsonArray(1, "b", null) },
            }
        );
    }

    public static TheoryData<string, object> Refused() =>
        new()
        {
            { "holds a number that is not finite", double.NaN },
            { "holds a number that is not finite", double.PositiveInfinity },
            { "holds a number that is not finite", float.NegativeInfinity },
            {
                "holds a DateTime, which can be in any time zone. Use DateTimeOffset",
                new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc)
            },
            { "holds a Byte[], which JSON does not have", new byte[] { 1 } },
            { "holds a Char, which JSON does not have", 'c' },
            { "holds a Private, which JSON does not have", new Private() },
            { "holds a DayOfWeek, which JSON does not have", DayOfWeek.Monday },
            {
                "holds a NameValueCollection, which JSON does not have",
                new NameValueCollection { ["name"] = "private" }
            },
            { "holds a XmlDocument, which JSON does not have", Xml("<a>private</a>") },
            {
                "holds a Int32[,], which JSON does not have",
                new[,]
                {
                    { 1, 2 },
                    { 3, 4 },
                }
            },
            {
                "holds a Int32 as a key, and not a text",
                new Dictionary<int, int> { [1] = 1 }
            },
            { "holds a JsonElement without a value", default(JsonElement) },
            { "has half of a surrogate pair", "private \ud800" },
            { "has half of a surrogate pair", "\udc00 private" },
            {
                "has half of a surrogate pair",
                new Dictionary<string, int> { ["\ud800"] = 1 }
            },
            { "has half of a surrogate pair", JsonValue.Create("private \ud800") },
            { NotUnicode, JsonElement.Parse("\"private \\ud800\"") },
            { NotUnicode, JsonElement.Parse("{\"\\ud800\": 1}") },
            { NotUnicode, JsonElement.Parse(NotUtf8) },
            { NotUnicode, JsonNode.Parse("\"private \\ud800\"")! },
            { NotUnicode, JsonNode.Parse("{\"private \\ud800\": 1}")! },
            { NotUnicode, JsonNode.Parse(NotUtf8)! },
            {
                "has an object with the same name twice",
                JsonNode.Parse("{\"private\": 1, \"private\": 2}")!
            },
        };

    [Theory]
    [MemberData(nameof(Refused), DisableDiscoveryEnumeration = true)]
    public void A_value_that_json_cannot_hold_is_refused_without_quoting_it(
        string problem,
        object value
    )
    {
        var values = new Dictionary<string, object?> { ["private"] = new[] { value } };
        var error = Assert.Throws<ArgumentException>(() => Write(values));
        Assert.Equal($"Sample.attributes {problem}.", error.Message);
    }

    [Fact]
    public void A_group_is_written_as_a_list_of_its_values()
    {
        (string Kind, string Value)[] claims = [("role", "admin"), ("role", "dev"), ("team", "a")];
        var lookup = claims.ToLookup(claim => claim.Kind, claim => claim.Value);
        AssertWritten(
            "{\"roles\":[\"admin\",\"dev\"],\"none\":[],"
                + "\"claims\":{\"role\":[\"admin\",\"dev\"],\"team\":[\"a\"]}}",
            new()
            {
                ["roles"] = lookup["role"],
                ["none"] = lookup["none"],
                ["claims"] = claims
                    .GroupBy(claim => claim.Kind, claim => claim.Value)
                    .ToDictionary(group => group.Key, group => group),
            }
        );
    }

    public static TheoryData<object> WithKeys() =>
        new()
        {
            Enumerable.Range(1, 3).ToLookup(number => $"private {number % 2}"),
            Enumerable.Empty<int>().ToLookup(number => "private"),
            Enumerable.Range(1, 3).GroupBy(number => "private"),
            new HeaderDictionary { ["private"] = "private" },
            new HeaderDictionary(),
            new HttpRequestMessage().Headers,
            new List<KeyValuePair<string, int>> { new("private", 1) },
            new List<KeyValuePair<string, int>>(),
            new StringDictionary { ["private"] = "private" },
            new StringDictionary(),
        };

    [Theory]
    [MemberData(nameof(WithKeys), DisableDiscoveryEnumeration = true)]
    public void A_collection_that_would_lose_its_keys_is_refused_also_when_it_is_empty(object value)
    {
        var error = Assert.Throws<ArgumentException>(() => Write(new() { ["private"] = value }));
        Assert.Equal(
            $"Sample.attributes holds a {value.GetType().Name}, which would lose its keys. "
                + "Use a Dictionary<string, object?>.",
            error.Message
        );
    }

    public static TheoryData<object> UpToTheLimits() =>
        new()
        {
            long.MinValue,
            ulong.MaxValue,
            (decimal)long.MinValue,
            (decimal)ulong.MaxValue,
            0.1m,
            // The last ones that round to a double between the limits.
            -9223372036854775295.9m,
            18446744073709550591.9m,
            JsonElement.Parse("-9223372036854775295.9"),
            JsonElement.Parse("18446744073709550591.9"),
            Math.BitIncrement(-9223372036854775808d),
            Math.BitDecrement(18446744073709551616d),
            MathF.BitDecrement(18446744073709551616f),
            JsonElement.Parse("-9223372036854775808"),
            JsonElement.Parse("18446744073709551615"),
            JsonElement.Parse("1.844674407370955e19"),
            JsonElement.Parse("1e-400"),
            JsonNode.Parse("18446744073709551615")!,
        };

    [Theory]
    [MemberData(nameof(UpToTheLimits), DisableDiscoveryEnumeration = true)]
    public void A_write_takes_a_number_up_to_the_limits(object value)
    {
        var values = new Dictionary<string, object?> { ["a"] = value };
        Assert.Equal(Write(values), Write(values, JsonOutput.StoredObject));
    }

    public static TheoryData<object> BeyondTheLimits() =>
        new()
        {
            (decimal)ulong.MaxValue + 1,
            (decimal)long.MinValue - 1,
            // The first ones that round to a limit.
            -9223372036854775296.0m,
            18446744073709550592.0m,
            JsonElement.Parse("-9223372036854775296.0"),
            JsonElement.Parse("18446744073709550592.0"),
            18446744073709551615.0m,
            decimal.MaxValue,
            -9223372036854775808d,
            18446744073709551616d,
            double.MaxValue,
            double.MinValue,
            18446744073709551616f,
            JsonElement.Parse("18446744073709551616"),
            JsonElement.Parse("-9223372036854775809"),
            JsonElement.Parse("18446744073709551615.0"),
            JsonElement.Parse("1e400"),
            JsonElement.Parse("[{\"a\": -1e400}]"),
            JsonNode.Parse("{\"a\": [1e20]}")!,
            JsonValue.Create(1e20),
            new List<object> { new Dictionary<string, double> { ["a"] = 1e20 } },
        };

    [Theory]
    [MemberData(nameof(BeyondTheLimits), DisableDiscoveryEnumeration = true)]
    public void A_write_refuses_a_number_beyond_the_limits(object value)
    {
        var values = new Dictionary<string, object?> { ["private"] = value };
        Assert.NotEmpty(Write(values));
        var error = Assert.Throws<ArgumentException>(() => Write(values, JsonOutput.StoredObject));
        Assert.Equal(
            "Sample.attributes holds a number outside -2^63 to 2^64. Send it as a text.",
            error.Message
        );
    }

    [Fact]
    public void A_net_value_in_a_node_is_written_as_outside_of_it()
    {
        var time = new DateTimeOffset(2026, 12, 22, 20, 33, 40, TimeSpan.FromHours(2));
        object[] values =
        [
            "é \"",
            true,
            byte.MaxValue,
            ulong.MaxValue,
            12.30m,
            0.1,
            0.1f,
            Guid.Parse("6b2f5c0e-8a55-4f43-9d0c-2f6b3b9a1c11"),
            time,
            new List<object?> { 1, null, time },
            new Dictionary<string, object?> { ["a"] = new[] { 1.5 } },
        ];
        foreach (var value in values)
        {
            Assert.Equal(
                Write(new() { ["a"] = value }),
                Write(new() { ["a"] = JsonValue.Create(value) })
            );
        }
    }

    [Fact]
    public void A_node_from_a_serializer_is_written_as_it_is()
    {
        const string Json = "{\"a\":[9007199254740993,1.10,1E+400,\"é \\\"\",true,false,null,{}]}";
        Assert.Equal(
            Json,
            Write(new() { ["a"] = JsonSerializer.Deserialize<JsonNode>(Json)!["a"] })
        );
        var values = JsonSerializer.Deserialize<List<JsonNode?>>("[1.10,\"é\",true,null]");
        Assert.Equal("{\"a\":[1.10,\"é\",true,null]}", Write(new() { ["a"] = values }));
    }

    public static TheoryData<string, JsonNode?> RefusedInANode() =>
        new()
        {
            {
                "holds a DateTime, which can be in any time zone. Use DateTimeOffset",
                new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc)
            },
            { "holds a number that is not finite", double.NaN },
            { "holds a number that is not finite", float.NegativeInfinity },
            { "holds a Byte[], which JSON does not have", JsonValue.Create(new byte[] { 1 }) },
            { "holds a Char, which JSON does not have", 'c' },
            { "holds a DayOfWeek, which JSON does not have", JsonValue.Create(DayOfWeek.Monday) },
            { "holds a TimeSpan, which JSON does not have", JsonValue.Create(TimeSpan.Zero) },
            { "holds a Private, which JSON does not have", JsonValue.Create(new Private()) },
            {
                "holds a DateTime, which can be in any time zone. Use DateTimeOffset",
                JsonValue.Create(new List<DateTime> { default })
            },
            {
                "holds a Int32 as a key, and not a text",
                JsonValue.Create(new Dictionary<int, int> { [1] = 1 })
            },
            {
                "has half of a surrogate pair",
                JsonValue.Create(new List<string> { "private \ud800" })
            },
        };

    [Theory]
    [MemberData(nameof(RefusedInANode), DisableDiscoveryEnumeration = true)]
    public void A_node_has_no_value_that_is_refused_outside_of_it(string problem, JsonNode? node)
    {
        var values = new Dictionary<string, object?>
        {
            ["private"] = new JsonObject { ["private"] = new JsonArray(node) },
        };
        var error = Assert.Throws<ArgumentException>(() => Write(values));
        Assert.Equal($"Sample.attributes {problem}.", error.Message);
    }

    [Theory]
    [InlineData("JValue", "3")]
    [InlineData("JValue", "\"private\"")]
    [InlineData("JArray", "[1,\"private\"]")]
    [InlineData("JObject", "{\"private\":[1.5,null]}")]
    public void A_value_of_newtonsoft_json_is_refused_until_it_is_converted(
        string type,
        string json
    )
    {
        var token = JToken.Parse(json);
        object[] holders =
        [
            token,
            new List<JToken> { token },
            new Dictionary<string, JToken> { ["private"] = token },
        ];
        foreach (var value in holders)
        {
            var error = Assert.Throws<ArgumentException>(() => Write(new() { ["a"] = value }));
            Assert.Equal(
                $"Sample.attributes holds a {type} of Newtonsoft.Json. "
                    + "Convert it with JsonNode.Parse(value.ToString(Formatting.None)).",
                error.Message
            );
        }
        var converted = JsonNode.Parse(token.ToString(Newtonsoft.Json.Formatting.None));
        Assert.Equal($"{{\"a\":{json}}}", Write(new() { ["a"] = converted }));
    }

    [Theory]
    [InlineData("\"private\"")]
    [InlineData("[\"private\"]")]
    [InlineData("{\"private\": 1}")]
    public void A_value_of_a_disposed_document_is_refused_with_a_hint(string json)
    {
        object[] values;
        using (var document = JsonDocument.Parse(json))
        {
            var element = document.RootElement;
            var used = NodeOf(element);
            values = [element, used, NodeOf(element)];
            Write(new() { ["a"] = element, ["b"] = used });
        }
        foreach (var value in values)
        {
            var error = Assert.Throws<ArgumentException>(() => Write(new() { ["a"] = value }));
            Assert.Equal(
                "Sample.attributes holds JSON of a JsonDocument that is disposed. "
                    + "Use JsonElement.Clone().",
                error.Message
            );
        }

        static JsonNode NodeOf(JsonElement element) =>
            element.ValueKind switch
            {
                JsonValueKind.Object => JsonObject.Create(element)!,
                JsonValueKind.Array => JsonArray.Create(element)!,
                _ => JsonValue.Create(element)!,
            };
    }

    [Fact]
    public void An_element_in_attributes_keeps_a_name_that_it_has_twice()
    {
        const string Json = "{\"a\":{\"b\":1,\"b\":2}}";
        var values = new Dictionary<string, object?>
        {
            ["a"] = JsonElement.Parse("{\"b\":1,\"b\":2}"),
        };
        Assert.Equal(Json, Write(values));
        Assert.Equal(Json, Write(values, JsonOutput.StoredObject));
    }

    [Fact]
    public void An_error_of_a_collection_of_the_caller_stays_as_it_is()
    {
        Exception[] errors =
        [
            new InvalidOperationException("private"),
            new ObjectDisposedException("private"),
        ];
        foreach (var expected in errors)
        {
            object?[] values = [Failing(expected), JsonValue.Create(Failing(expected))];
            foreach (var value in values)
            {
                var error = Assert.ThrowsAny<Exception>(() => Write(new() { ["a"] = value }));
                Assert.Same(expected, error);
            }
        }

        static IEnumerable<int> Failing(Exception error)
        {
            yield return 1;
            throw error;
        }
    }

    [Fact]
    public void A_value_that_holds_itself_is_refused()
    {
        var map = new Dictionary<string, object?>();
        map["self"] = map;
        var list = new List<object?>();
        list.Add(list);
        foreach (
            var values in new[]
            {
                map,
                new() { ["list"] = list },
            }
        )
        {
            var error = Assert.Throws<ArgumentException>(() => Write(values));
            Assert.Equal(
                "Sample.attributes holds itself, or is nested deeper than 200 levels.",
                error.Message
            );
        }
    }

    [Fact]
    public void The_deepest_value_that_is_written_can_be_read_inside_a_page()
    {
        object? deepest = null;
        for (var depth = 1; depth < 200; depth++)
        {
            deepest = new Dictionary<string, object?> { ["a"] = deepest };
        }
        var json = Write(new() { ["a"] = deepest });
        var page = $"{{\"data\": [{{\"user\": {json}}}]}}";
        PermitJson.Read(Encoding.UTF8.GetBytes(page), JsonInput.Any);
        Assert.Throws<ArgumentException>(() => Write(new() { ["a"] = new ArrayList { deepest } }));
    }

    [Fact]
    public void A_list_or_map_with_null_is_refused()
    {
        string[] items = ["a", null!];
        var list = Assert.Throws<ArgumentException>(() =>
            Fields(fields =>
                fields.Required("roles", items, JsonOutput.List<string>(JsonOutput.Text))
            )
        );
        Assert.Equal("Sample.roles holds null.", list.Message);

        var members = new Dictionary<string, string> { ["a"] = null! };
        var map = Assert.Throws<ArgumentException>(() =>
            Fields(fields =>
                fields.Required("headers", members, JsonOutput.Map<string>(JsonOutput.Text))
            )
        );
        Assert.Equal("Sample.headers holds null.", map.Message);
    }

    [Fact]
    public void Left_out_null_and_a_value_are_three_different_requests()
    {
        string? none = null;
        bool? unset = null;
        var json = Fields(fields =>
        {
            fields.Required("required", "a", JsonOutput.Text);
            fields.RequiredOrNull("required_null", none, JsonOutput.Text);
            fields.RequiredOrNull("required_unset", unset, JsonOutput.Boolean);
            fields.RequiredOrNull("required_set", (bool?)false, JsonOutput.Boolean);
            fields.Optional("left_out", none, JsonOutput.Text);
            fields.Optional("unset", unset, JsonOutput.Boolean);
            fields.Optional("set", (long?)0, JsonOutput.Integer);
            fields.Optional("kept", none, clear: false, JsonOutput.Text);
            fields.Optional("cleared", none, clear: true, JsonOutput.Text);
            fields.Optional("cleared_unset", unset, clear: true, JsonOutput.Boolean);
            fields.Optional("replaced", "", clear: false, JsonOutput.Text);
        });
        Assert.Equal(
            "{\"required\":\"a\",\"required_null\":null,\"required_unset\":null,"
                + "\"required_set\":false,\"set\":0,\"cleared\":null,\"cleared_unset\":null,"
                + "\"replaced\":\"\"}",
            json
        );
    }

    [Fact]
    public void A_value_that_is_also_cleared_is_refused()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            Fields(fields => fields.Optional("email", "private", clear: true, JsonOutput.Text))
        );
        Assert.Equal(
            "Sample.email has a value, so the request cannot also clear it.",
            error.Message
        );
    }

    private static void AssertWritten(string expected, Dictionary<string, object?> values) =>
        Assert.Equal(expected, Write(values));

    private static string Write(Dictionary<string, object?> values) =>
        Write(values, JsonOutput.AnyObject);

    private static string Write(
        Dictionary<string, object?> values,
        JsonWrite<IReadOnlyDictionary<string, object?>> write
    )
    {
        var json = Fields(fields => fields.Required("attributes", values, write));
        return json["{\"attributes\":".Length..^1];
    }

    private static string Fields(Action<JsonObjectOutput> write) =>
        Encoding.UTF8.GetString(PermitJson.Write(write, (json, action) =>
            {
                var fields = json.Object("Sample");
                action(fields);
                fields.End();
            }));

    private static XmlDocument Xml(string text)
    {
        var document = new XmlDocument();
        document.LoadXml(text);
        return document;
    }

    private sealed class Private
    {
        public override string ToString() => "private";
    }
}
