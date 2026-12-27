using System.Globalization;
using System.Text;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitTests;

public class JsonReadingTests
{
    [Theory]
    [InlineData("9007199254740993", 9007199254740993)]
    [InlineData("9223372036854775807", long.MaxValue)]
    [InlineData("-9223372036854775808", long.MinValue)]
    public void An_integer_keeps_every_digit(string json, long expected) =>
        Assert.Equal(expected, Read(json, JsonInput.Integer));

    [Theory]
    [InlineData("9223372036854775808")]
    [InlineData("1.5")]
    [InlineData("\"1\"")]
    [InlineData("null")]
    public void Another_value_than_a_64_bit_integer_is_refused(string json) =>
        AssertProblem("the body must be an integer of up to 64 bits", json, JsonInput.Integer);

    [Theory]
    [InlineData("2026-12-22T18:33:40.123456+00:00")]
    [InlineData("2026-12-22T18:33:40.123456Z")]
    [InlineData("2026-12-22T18:33:40.123456")]
    [InlineData("2026-12-22T20:33:40.123456+02:00")]
    [InlineData("2026-12-22T09:03:40.123456-09:30")]
    public void A_time_is_in_utc_also_without_an_offset(string text)
    {
        var time = Read($"\"{text}\"", JsonInput.Time);
        Assert.Equal(TimeSpan.Zero, time.Offset);
        Assert.Equal(
            "2026-12-22T18:33:40.1234560+00:00",
            time.ToString("O", CultureInfo.InvariantCulture)
        );
    }

    [Theory]
    [InlineData("0001-01-01T00:00:00.0000000")]
    [InlineData("9999-12-31T23:59:59.9999999")]
    public void The_first_and_the_last_time_do_not_depend_on_the_zone_of_the_machine(string text)
    {
        var time = Read($"\"{text}\"", JsonInput.Time);
        Assert.Equal($"{text}+00:00", time.ToString("O", CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("\"yesterday\"")]
    [InlineData("\"\"")]
    [InlineData("1766428420")]
    public void Another_value_than_a_time_is_refused(string json) =>
        AssertProblem("the body must be a date and time", json, JsonInput.Time);

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void A_boolean_is_read(string json, bool expected) =>
        Assert.Equal(expected, Read(json, JsonInput.Boolean));

    [Fact]
    public void A_text_a_boolean_and_a_list_are_checked()
    {
        AssertProblem("the body must be a text", "1", JsonInput.Text);
        AssertProblem("the body is blank", "\" \"", JsonInput.Key);
        AssertProblem("the body must be true or false", "\"true\"", JsonInput.Boolean);
        AssertProblem("the body must be a list", "{}", JsonInput.List(JsonInput.Text));
        AssertProblem("the body[] must be a text", "[\"a\", null]", JsonInput.List(JsonInput.Text));
        AssertProblem("the body{} must be a text", "{\"a\": 1}", JsonInput.Map(JsonInput.Text));
        AssertProblem("the body must be an object", "[]", JsonInput.AnyObject);
    }

    [Fact]
    public void One_text_can_stand_for_a_list_of_texts()
    {
        Assert.Equal(["a"], Read("\"a\"", JsonInput.TextOrList));
        Assert.Equal(["a", "b"], Read("[\"a\", \"b\"]", JsonInput.TextOrList));
        AssertProblem("the body must be a list", "1", JsonInput.TextOrList);
    }

    [Theory]
    [InlineData("{\"roles\": [\"a\", \"b\"]}")]
    [InlineData("{\"roles\": {\"data\": [\"a\", \"b\"], \"total_count\": 2}}")]
    public void A_list_can_be_in_a_field(string json) =>
        Assert.Equal(["a", "b"], Read(json, JsonInput.ListIn("roles", JsonInput.Text)));

    [Fact]
    public void A_list_in_a_field_must_be_there()
    {
        var read = JsonInput.ListIn("roles", JsonInput.Text);
        AssertProblem("list.roles is missing", "{}", read);
        AssertProblem("list.roles is null", "{\"roles\": null}", read);
        AssertProblem("list.roles must be an object", "{\"roles\": 1}", read);
        AssertProblem("page.data is missing", "{\"roles\": {}}", read);
        AssertProblem("list.roles[] must be a text", "{\"roles\": [1]}", read);
    }

    [Theory]
    [InlineData("[]", true)]
    [InlineData("[{\"data\": []}]", true)]
    [InlineData("{\"data\": []}", false)]
    [InlineData("\"[]\"", false)]
    [InlineData("null", false)]
    public void A_list_can_be_told_from_other_values(string json, bool expected) =>
        Assert.Equal(expected, Read(json, body => body.IsList));

    [Theory]
    [InlineData("{\"key\": \"private\", \"key\": \"private\"}")]
    [InlineData("{\"attributes\": {\"private\": 1, \"private\": 1}}")]
    [InlineData("[{\"a\": 1, \"\\u0061\": 1}]")]
    public void The_same_name_twice_is_refused_at_any_depth(string json) =>
        AssertProblem("the body has an object with the same name twice", json, JsonInput.Any);

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("<html>private</html>")]
    [InlineData("{} {}")]
    [InlineData("{\"a\": 1,}")]
    [InlineData("{\"a\": NaN}")]
    public void Text_that_is_not_json_is_refused_without_quoting_it(string json) =>
        AssertProblem("the body is not valid JSON", json, JsonInput.Any);

    [Fact]
    public void Bytes_that_are_not_utf8_are_refused()
    {
        AssertNotUtf8("\"é\"", JsonInput.Text);
        AssertNotUtf8("{\"é\": \"a\"}", JsonInput.AnyObject);
        AssertNotUtf8("{\"é\": \"a\"}", JsonInput.Values);
        AssertNotUtf8("{\"é\": \"a\"}", JsonInput.Map(JsonInput.Text));
    }

    [Fact]
    public void Half_of_a_surrogate_pair_is_refused()
    {
        const string Problem =
            "the body has text that is not valid Unicode, such as half of a surrogate pair";
        AssertProblem(Problem, "\"private \\ud800\"", JsonInput.Text);
        AssertProblem(Problem, "\"2026-12-22T18:33:40\\ud800\"", JsonInput.Time);
        AssertProblem(Problem, "{\"a\": {\"private \\ud800\": 1}}", JsonInput.Any);
    }

    [Fact]
    public void A_body_that_is_nested_too_deep_is_refused()
    {
        var levels = 256;
        Read(new string('[', levels) + new string(']', levels), JsonInput.Any);
        levels++;
        var json = new string('[', levels) + new string(']', levels);
        AssertProblem("the body is not valid JSON", json, JsonInput.Any);
    }

    [Fact]
    public void An_object_with_any_content_keeps_its_values()
    {
        const string Json = "{\"n\": 9007199254740993, \"d\": 1.10, \"none\": null}";
        var reply = Read(Json, JsonInput.AnyObject);
        Assert.Equal(9007199254740993, reply["n"].GetInt64());
        Assert.Equal("1.10", reply["d"].GetRawText());
        Assert.Equal(JsonValueKind.Null, reply["none"].ValueKind);

        var values = Read(Json, JsonInput.Values);
        Assert.Equal(9007199254740993, Assert.IsType<JsonElement>(values["n"]).GetInt64());
        Assert.Null(values["none"]);
    }

    private static T Read<T>(string json, JsonRead<T> read) =>
        PermitJson.Read(Encoding.UTF8.GetBytes(json), read);

    private static void AssertNotUtf8<T>(string json, JsonRead<T> read)
    {
        var body = Encoding.Latin1.GetBytes(json);
        var error = Assert.Throws<JsonException>(() => PermitJson.Read(body, read));
        Assert.Equal($"the body {PermitJson.NotUnicode}", error.Message);
    }

    private static void AssertProblem<T>(string message, string json, JsonRead<T> read)
    {
        var error = Assert.Throws<JsonException>(() => Read(json, read));
        Assert.Equal(message, error.Message);
        // An exception of the parser can quote the body.
        Assert.Null(error.InnerException);
    }
}
