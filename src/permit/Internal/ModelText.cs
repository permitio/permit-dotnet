using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace PermitSDK.Internal;

/// <summary>
/// Builds the text of a model, such as <c>UserRead { Key = anna, Email = [REDACTED] }</c>.
/// </summary>
internal sealed class ModelText(string model)
{
    private readonly StringBuilder text = new(model + " {");
    private string separator = " ";
    private bool isCut;

    /// <summary>
    /// Adds a property, unless it is null. The text of a value that is too deep for a request, such
    /// as one that holds itself, ends there with three dots.
    /// </summary>
    public ModelText Add(string name, object? value)
    {
        if (value is not null)
        {
            text.Append(separator).Append(name).Append(" = ");
            isCut = false;
            Append(value, depth: 1);
            separator = ", ";
        }
        return this;
    }

    /// <summary>
    /// Adds a property that can hold a credential or personal data, without its value.
    /// </summary>
    public ModelText Redact(string name, object? value) =>
        Add(name, value is null ? null : Redactor.Marker);

    /// <summary>Adds a property that says to clear a value, if it does.</summary>
    public ModelText AddFlag(string name, bool value) => Add(name, value ? true : null);

    public override string ToString() => $"{text} }}";

    private void Append(object value, int depth)
    {
        switch (value)
        {
            case string line:
                AppendLine(line);
                break;
            case JsonElement element:
                AppendLine(element.GetRawText());
                break;
            case DateTimeOffset time:
                text.Append(time.ToString("O", CultureInfo.InvariantCulture));
                break;
            case IDictionary members:
                AppendAll("{", members.Keys.Cast<object>(), "}", members, depth);
                break;
            case IEnumerable items:
                AppendAll("[", items.Cast<object?>(), "]", null, depth);
                break;
            default:
                AppendLine(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
                break;
        }
    }

    private void AppendAll(
        string start,
        IEnumerable<object?> items,
        string end,
        IDictionary? values,
        int depth
    )
    {
        if (depth > JsonOutput.MaxDepth)
        {
            text.Append("...");
            isCut = true;
            return;
        }
        text.Append(start);
        var next = "";
        foreach (var item in items)
        {
            text.Append(next);
            Append(item ?? "null", depth + 1);
            if (values is not null)
            {
                text.Append(": ");
                Append(values[item!] ?? "null", depth + 1);
            }
            if (isCut)
            {
                return;
            }
            next = ", ";
        }
        text.Append(end);
    }

    /// <summary>
    /// Appends text on one line, because a line break in a reply could forge a line of a log.
    /// </summary>
    private void AppendLine(string line)
    {
        foreach (var c in line)
        {
            var isBreak = char.IsControl(c) || c is '\u2028' or '\u2029';
            text.Append(isBreak ? ' ' : c);
        }
    }
}
