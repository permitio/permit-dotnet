using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>
/// The text of a value is the one that the API stores when this client saves the same value.
/// </summary>
public class AttributeFilterTests
{
    private static readonly string[] Gold = ["gold"];

    public static TheoryData<object, string> Values =>
        new()
        {
            { "Gold & more", "Gold%20%26%20more" },
            { "", "" },
            { true, "true" },
            { false, "false" },
            { 10, "10" },
            { (short)-3, "-3" },
            { long.MaxValue, "9223372036854775807" },
            { ulong.MaxValue, "18446744073709551615" },
            { JsonSerializer.SerializeToElement(1.5), "1.5" },
            { JsonNode.Parse("\"a\"")!, "a" },
            // The client sends these without a fraction, so the API stores integers.
            { 10.0, "10" },
            { -0.0, "0" },
            { 12345678.0, "12345678" },
            { 1e16, "10000000000000000" },
            { 0.5, "0.5" },
            { 0.1f, "0.1" },
            { -123.25, "-123.25" },
            { -1.5e-7, "-0.00000015" },
            { 2e-44, "0.00000000000000000000000000000000000000000002" },
            { 1234567890123456.8, "1234567890123456.8" },
            { JsonNode.Parse("1e3")!, "1000.0" },
            { 9999999999999998.0m, "9999999999999998.0" },
            { 10000000000000000.0m, "10000000000000000" },
            { -1.2345678901234568e17, "-123456789012345680" },
            { 2e23, "200000000000000000000000" },
            { 10m, "10" },
            { 10.0m, "10.0" },
            { -0.0m, "0.0" },
            { 12.30m, "12.3" },
            { 0.1234567890123456789m, "0.12345678901234568" },
        };

    [Theory]
    [MemberData(nameof(Values))]
    public void Writes_a_value_as_the_API_stores_it(object value, string text)
    {
        Assert.Equal($"?attr_a={text}", Encoded(("a", value)));
    }

    [Fact]
    public void Adds_each_attribute_after_the_other_filters()
    {
        var query = new Query()
            .AddFilter("search", "doc")
            .AddAttributes(new Dictionary<string, object?> { ["a b"] = 1, ["c"] = "2" });
        Assert.Equal("?search=doc&attr_a%20b=1&attr_c=2", query.Encoded());
        Assert.Equal("", new Query().AddAttributes(null).Encoded());
    }

    public static TheoryData<object> OtherValues =>
        [
            double.NaN,
            double.PositiveInfinity,
            JsonNode.Parse("1e400")!,
            Gold,
            new Dictionary<string, object?> { ["tier"] = "gold" },
            new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            "half \ud800 pair",
        ];

    [Theory]
    [MemberData(nameof(OtherValues))]
    public void Refuses_a_value_that_no_attribute_can_equal(object value)
    {
        Assert.Throws<ArgumentException>(() => Encoded(("a", value)));
    }

    [Fact]
    public void Refuses_an_empty_map_a_missing_value_and_a_blank_name()
    {
        var empty = Assert.Throws<ArgumentException>(() => Encoded());
        Assert.StartsWith(
            "The filter by attributes has no attribute, and the API could return every item",
            empty.Message,
            StringComparison.Ordinal
        );
        var missing = Assert.Throws<ArgumentException>(() => Encoded(("a", null)));
        Assert.Equal("Attributes.a is null, and must have a value.", missing.Message);
        Assert.Throws<ArgumentException>(() => Encoded(("a", 1), (" ", 1)));
        Assert.Throws<ArgumentException>(() => Encoded(("\ud83d", 1)));
    }

    [Fact]
    public void An_error_names_the_attribute_and_not_its_value()
    {
        var error = Assert.Throws<ArgumentException>(() => Encoded(("tier", Gold)));
        Assert.Contains("tier", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("gold", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_number_keeps_its_value_without_an_exponent()
    {
        var random = new Random(1);
        for (var i = 0; i < 10_000; i++)
        {
            var value = BitConverter.Int64BitsToDouble(random.NextInt64());
            if (!double.IsFinite(value))
            {
                continue;
            }
            var text = Encoded(("a", value))["?attr_a=".Length..];
            Assert.DoesNotContain('E', text);
            Assert.Equal(value, double.Parse(text, CultureInfo.InvariantCulture));
        }
    }

    private static string Encoded(params (string Name, object? Value)[] attributes) =>
        new Query()
            .AddAttributes(attributes.ToDictionary(member => member.Name, member => member.Value))
            .Encoded();
}
