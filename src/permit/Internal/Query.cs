using System.Text;

namespace PermitSDK.Internal;

/// <summary>The query parameters of one request, in the order they were added.</summary>
internal sealed class Query
{
    private readonly StringBuilder parameters = new();

    /// <summary>Creates a query without parameters.</summary>
    public Query() { }

    /// <summary>Creates a query that starts with the parameters of another one.</summary>
    public Query(Query other) => parameters.Append(other.parameters);

    /// <summary>Adds a parameter, unless its value is null.</summary>
    /// <exception cref="ArgumentException">
    /// The name or the value is not valid Unicode text.
    /// </exception>
    public Query Add(string name, string? value)
    {
        if (value is null)
        {
            return this;
        }
        if (
            PercentEncoder.Encode(name) is not { } left
            || PercentEncoder.Encode(value) is not { } right
        )
        {
            throw new ArgumentException($"The query parameter {name} is not valid Unicode text");
        }
        parameters.Append(parameters.Length == 0 ? '?' : '&');
        parameters.Append(left).Append('=').Append(right);
        return this;
    }

    /// <summary>Adds a parameter once for each value, which is how the API reads a list.</summary>
    /// <exception cref="ArgumentException">A value is not valid Unicode text.</exception>
    public Query AddAll(string name, IEnumerable<string> values)
    {
        foreach (var value in values)
        {
            Add(name, value);
        }
        return this;
    }

    /// <summary>Adds a filter of a list, unless it is null.</summary>
    /// <exception cref="ArgumentException">
    /// The value is blank. The API can take that for no filter, and return every item.
    /// </exception>
    public Query AddFilter(string name, string? value) =>
        value is null || !string.IsNullOrWhiteSpace(value)
            ? Add(name, value)
            : throw NoFilter(name, "is blank");

    /// <summary>Adds a filter with several values, unless it is null.</summary>
    /// <exception cref="ArgumentException">There is no value, or one is blank.</exception>
    public Query AddFilter(string name, IReadOnlyCollection<string>? values)
    {
        if (values is null)
        {
            return this;
        }
        if (values.Count == 0)
        {
            throw NoFilter(name, "has no values");
        }
        return values.Any(string.IsNullOrWhiteSpace)
            ? throw NoFilter(name, "has a blank value")
            : AddAll(name, values);
    }

    /// <summary>Returns the encoded query with its question mark, or an empty text.</summary>
    public string Encoded() => parameters.ToString();

    /// <summary>Returns the exception for a filter that the API could take for none.</summary>
    public static ArgumentException NoFilter(string name, string problem) =>
        new(
            $"The filter {name} {problem}, and the API could return every item for it."
                + " Set it to null to read every item."
                + " If nothing may be listed, do not make the call."
        );
}
