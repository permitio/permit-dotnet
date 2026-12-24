using System.Globalization;
using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>
/// The filters of a list by the values of attributes. The API compares the text of a stored value,
/// so each value is sent as the text that the API stores when this client saves the same value.
/// </summary>
internal static class AttributeFilters
{
    /// <summary>The API writes a whole decimal below this with ".0", and others without.</summary>
    private const double FirstWithoutFraction = 1e16;

    /// <summary>Adds a filter for each attribute, unless the map is null.</summary>
    /// <exception cref="ArgumentException">
    /// The map is empty, a name is blank, or no attribute can be equal to a value.
    /// </exception>
    public static Query AddAttributes(
        this Query query,
        IReadOnlyDictionary<string, object?>? attributes
    )
    {
        if (attributes is null)
        {
            return query;
        }
        if (attributes.Count == 0)
        {
            throw Query.NoFilter("by attributes", "has no attribute");
        }
        foreach (var (name, value) in attributes)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("The filter by attributes has a blank name.");
            }
            query.Add($"attr_{name}", TextOf(name, value));
        }
        return query;
    }

    private static string TextOf(string name, object? value)
    {
        // The same rules as in a question to the PDP. A write also limits the size of a number.
        var body = PermitJson.Write(value, (json, given) =>
        {
            var attributes = json.Object("Attributes");
            attributes.Required(name, given, JsonOutput.Any);
            attributes.End();
        });
        var json = new Utf8JsonReader(body);
        // The start of the object, the name, and the value.
        json.Read();
        json.Read();
        json.Read();
        return json.TokenType switch
        {
            JsonTokenType.String => json.GetString()!,
            JsonTokenType.True => "true",
            JsonTokenType.False => "false",
            JsonTokenType.Number => NumberOf(name, JsonElement.ParseValue(ref json).GetRawText()),
            _ => throw new ArgumentException(
                $"The filter by the attribute {name} needs a text, a number, true or false."
            ),
        };
    }

    private static string NumberOf(string name, string json)
    {
        if (!json.AsSpan().ContainsAny('.', 'e', 'E'))
        {
            return json == "-0" ? "0" : json;
        }
        var value = double.Parse(json, CultureInfo.InvariantCulture);
        return double.IsFinite(value)
            ? DecimalOf(value)
            : throw new ArgumentException(
                $"The filter by the attribute {name} has a number that is too large for the API."
            );
    }

    /// <summary>
    /// Writes a decimal as the API does: rounded to a double, and without exponent.
    /// </summary>
    private static string DecimalOf(double value)
    {
        // The shortest text that reads back as the same double, such as 1.5E-07.
        var parts = Math.Abs(value).ToString("R", CultureInfo.InvariantCulture).Split('E');
        var exponent = parts.Length == 1 ? 0 : int.Parse(parts[1], CultureInfo.InvariantCulture);
        var dot = parts[0].IndexOf('.', StringComparison.Ordinal);
        var whole = (dot < 0 ? parts[0].Length : dot) + exponent;
        var digits = parts[0].Replace(".", "", StringComparison.Ordinal);
        if (whole < 1)
        {
            digits = new string('0', 1 - whole) + digits;
            whole = 1;
        }
        digits = digits.PadRight(whole, '0');
        var fraction = digits[whole..];
        if (fraction.Length == 0 && Math.Abs(value) < FirstWithoutFraction)
        {
            fraction = "0";
        }
        var text = fraction.Length == 0 ? digits : $"{digits[..whole]}.{fraction}";
        return value < 0 ? $"-{text}" : text;
    }
}
