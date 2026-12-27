using System.Text;
using System.Text.RegularExpressions;

namespace ApiSpecs;

/// <summary>Writes the C# source of the models.</summary>
internal sealed partial class ModelWriter
{
    /// <summary>The first line of each generated file.</summary>
    public const string Header =
        "// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.\n";

    private const int MaxWidth = 100;
    private const string Member = "    ";
    private const string Statement = "        ";
    private const string Argument = "            ";

    private readonly StringBuilder source = new(Header);

    private ModelWriter() { }

    public static string Write(Model model)
    {
        var writer = new ModelWriter();
        writer.Start("PermitSDK.Api", UsingsOf(model.Fields.Select(field => field.Type.Name)));
        DocText.Write(writer.source, "", model.Description);
        if (model.Values is null)
        {
            writer.WriteRecord(model);
        }
        else
        {
            writer.WriteEnum(model.Name, model.Values);
        }
        return writer.source.ToString();
    }

    /// <summary>
    /// Writes the class that writes each request body that holds only a list.
    /// </summary>
    public static string WriteListBodies(IEnumerable<ModelPlan.ListBody> bodies)
    {
        var writer = new ModelWriter();
        writer.Start("PermitSDK.Internal", ["PermitSDK.Api"]);
        DocText.Write(writer.source, "", ["Writes the request bodies that hold only a list."]);
        writer.Line("internal static class ListBodies");
        writer.Line("{");
        var separator = "";
        foreach (var body in bodies)
        {
            writer.source.Append(separator);
            writer.Call(
                $"{Member}public static void {body.Schema}",
                ["JsonOutput json", $"{body.Type.Name} items"],
                ""
            );
            writer.Line($"{Member}{{");
            writer.Line($"{Statement}var fields = json.Object(\"{body.Schema}\");");
            writer.Call(
                $"{Statement}fields.Required",
                [Literal(body.Json), "items", body.Type.Writer!],
                ";"
            );
            writer.Line($"{Statement}fields.End();");
            writer.Line($"{Member}}}");
            separator = "\n";
        }
        writer.Line("}");
        return writer.source.ToString();
    }

    public static string Literal(string text)
    {
        var literal = new StringBuilder("\"");
        foreach (var c in text)
        {
            literal.Append(
                c switch
                {
                    '"' or '\\' => $"\\{c}",
                    < ' ' or > '~' => $"\\u{(int)c:x4}",
                    _ => c.ToString(),
                }
            );
        }
        return literal.Append('"').ToString();
    }

    /// <summary>
    /// Returns the name of the property for a value, such as Level1 for LEVEL_1.
    /// </summary>
    public static string ConstantOf(string value) =>
        string.Concat(
            Separators()
                .Split(value)
                .Select(word => word.Any(char.IsLower) ? word : word.ToLowerInvariant())
                .Select(DocText.Capitalize)
        );

    private static List<string> UsingsOf(IEnumerable<string> types)
    {
        var all = string.Concat(types);
        List<string> usings = ["PermitSDK.Internal"];
        if (all.Contains("JsonElement", StringComparison.Ordinal))
        {
            usings.Insert(0, "System.Text.Json");
        }
        if (all.Contains("Dictionary", StringComparison.Ordinal))
        {
            usings.Insert(0, "System.Collections.ObjectModel");
        }
        return usings;
    }

    private void Start(string name, List<string> usings)
    {
        Line("#nullable enable");
        Line("");
        foreach (var used in usings)
        {
            Line($"using {used};");
        }
        Line("");
        Line($"namespace {name};");
        Line("");
    }

    private void WriteEnum(string name, IReadOnlyList<string> values)
    {
        Line($"public readonly record struct {name}");
        Line("{");
        Line($"{Member}private readonly string? value;");
        Line("");
        DocText.Write(source, Member, ["Wraps a value, also one that this version does not know."]);
        Line($"{Member}/// <param name=\"value\">The value as the API writes it.</param>");
        Line($"{Member}public {name}(string value)");
        Line($"{Member}{{");
        Line($"{Statement}ArgumentNullException.ThrowIfNull(value);");
        Line($"{Statement}this.value = value;");
        Line($"{Member}}}");
        foreach (var value in values)
        {
            Line("");
            DocText.Write(source, Member, [$"The value {DocText.Code(value)}."]);
            Assign(
                $"{Member}public static {name} {ConstantOf(value)} {{ get; }}",
                " =",
                $"new({Literal(value)});"
            );
        }
        Line("");
        DocText.Write(source, Member, ["The value as the API writes it."]);
        Line($"{Member}public string Value => value ?? \"\";");
        Line("");
        DocText.Write(source, Member, ["Returns the value as the API writes it."]);
        Line($"{Member}public override string ToString() => Value;");
        Line("");
        Assign(
            $"{Member}internal static {name} ReadJson(JsonInput json)",
            " =>",
            "new(JsonInput.Text(json));"
        );
        Line("");
        Line($"{Member}internal static void WriteJson(JsonOutput json, {name} value) =>");
        Line($"{Statement}JsonOutput.Text(json, value.Value);");
        Line("}");
    }

    private void WriteRecord(Model model)
    {
        Line($"public sealed record {model.Name}");
        Line("{");
        foreach (var field in model.Fields)
        {
            WriteProperty(model, field);
        }
        if (model.IsReply)
        {
            WriteReader(model);
        }
        if (model.IsRequest)
        {
            WriteWriter(model);
        }
        WriteText(model);
        Line("}");
    }

    private void WriteProperty(Model model, ModelField field)
    {
        var mustSet = model.MustSet(field);
        DocText.Write(source, Member, DescriptionOf(field));
        var name =
            $"{Member}public {(mustSet ? "required " : "")}{TypeOf(model, field)} {field.Name}";
        var line = $"{name} {{ get; init; }}";
        if ($"{line} =".Length > MaxWidth)
        {
            line = $"{name}\n{Member}{{\n{Statement}get;\n{Statement}init;\n{Member}}}";
        }
        var start = field.Fallback ?? field.Type.Empty;
        // A value type starts with false or 0 by itself.
        if (mustSet || !model.HasValue(field) || start is null or "false" or "0")
        {
            Line(line);
        }
        else
        {
            Assign(line, " =", $"{start};");
        }
        Line("");
        if (field.HasClear)
        {
            DocText.Write(source, Member, field.ClearText);
            Line($"{Member}public bool Clear{field.Name} {{ get; init; }}");
            Line("");
        }
    }

    private static List<string> DescriptionOf(ModelField field)
    {
        List<string> description = [.. field.Description];
        if (description.Count == 0)
        {
            var isPlain = field.Type != ModelType.Boolean && field.Type != ModelType.Time;
            description.Add(
                isPlain
                    ? $"The {DocText.WordsOf(field.Name)}."
                    : $"The value of {DocText.Code(field.Json)}."
            );
        }
        if (field.NullText is { } text)
        {
            description.Add(text);
        }
        if (field.Type == ModelType.AnyObject(isRequest: true))
        {
            description.Add("The client refuses a number of 2^64 or more. Send it as a text.");
        }
        return description;
    }

    private static string TypeOf(Model model, ModelField field) =>
        model.HasValue(field) ? field.Type.Name : $"{field.Type.Name}?";

    private void WriteReader(Model model)
    {
        Line($"{Member}internal static {model.Name} ReadJson(JsonInput json)");
        Line($"{Member}{{");
        Line($"{Statement}var fields = json.Object(\"{model.Name}\");");
        Line($"{Statement}return new()");
        Line($"{Statement}{{");
        foreach (var field in model.Fields)
        {
            var hasValue = model.HasValue(field);
            var method =
                hasValue && field.IsRequired ? "Required"
                : field.Type.IsValue ? "OptionalValue"
                : "Optional";
            List<string> arguments = [Literal(field.Json), Qualified(model, field.Type.Reader)];
            if (!hasValue && field.IsRequired)
            {
                arguments.Add("mustExist: true");
            }
            Call(
                $"{Argument}{field.Name} = fields.{method}",
                arguments,
                hasValue && !field.IsRequired ? $" ?? {field.Fallback}," : ","
            );
        }
        Line($"{Statement}}};");
        Line($"{Member}}}");
        Line("");
    }

    private void WriteWriter(Model model)
    {
        Line($"{Member}internal static void WriteJson(JsonOutput json, {model.Name} value)");
        Line($"{Member}{{");
        Line($"{Statement}var fields = json.Object(\"{model.Name}\");");
        foreach (var field in model.Fields)
        {
            var hasValue = model.HasValue(field);
            var method =
                hasValue ? "Required"
                : field.IsRequired ? "RequiredOrNull"
                : "Optional";
            List<string> arguments = [Literal(field.Json), ValueOf(model, field)];
            if (field.HasClear)
            {
                arguments.Add($"value.Clear{field.Name}");
            }
            arguments.Add(Qualified(model, field.Type.Writer!));
            Call($"{Statement}fields.{method}", arguments, ";");
        }
        Line($"{Statement}fields.End();");
        Line($"{Member}}}");
        Line("");
    }

    /// <summary>
    /// Returns the code of a reader or writer with the namespace before the type, if a property has
    /// the name of the type. The name alone then means the property.
    /// </summary>
    private static string Qualified(Model model, string code) =>
        model.Fields.Any(field => code.StartsWith($"{field.Name}.", StringComparison.Ordinal))
            ? $"Api.{code}"
            : code;

    /// <summary>
    /// Returns the value to write. A secret for a proxy config gives it its auth mechanism.
    /// </summary>
    private static string ValueOf(Model model, ModelField field) =>
        field.Type.Name == "AuthMechanism"
        && model.Fields.Any(other => other.Type.Name == "ProxyConfigSecret")
            ? $"ProxyConfigSecret.MechanismFor(value.Secret, value.{field.Name})"
            : $"value.{field.Name}";

    private void WriteText(Model model)
    {
        DocText.Write(
            source,
            Member,
            [
                "Returns the values for a log. Credentials, settings, values of attributes, and "
                    + "names and email addresses of people show as [REDACTED].",
            ]
        );
        Line($"{Member}public override string ToString() =>");
        Line($"{Statement}new ModelText(\"{model.Name}\")");
        foreach (var field in model.Fields)
        {
            var method = field.IsRedacted ? "Redact" : "Add";
            Line($"{Argument}.{method}(\"{field.Name}\", {field.Name})");
            if (field.HasClear)
            {
                Line($"{Argument}.AddFlag(\"Clear{field.Name}\", Clear{field.Name})");
            }
        }
        Line($"{Argument}.ToString();");
    }

    /// <summary>
    /// Writes a call on one line if it fits, and else with one argument on each line.
    /// </summary>
    private void Call(string start, List<string> arguments, string end)
    {
        var line = $"{start}({string.Join(", ", arguments)}){end}";
        if (line.Length <= MaxWidth)
        {
            Line(line);
            return;
        }
        var indent = start[..^start.TrimStart().Length];
        Line($"{start}(");
        for (var i = 0; i < arguments.Count; i++)
        {
            Line($"{indent}{Member}{arguments[i]}{(i < arguments.Count - 1 ? "," : "")}");
        }
        Line($"{indent}){end}");
    }

    /// <summary>Writes a member and its value on one line if they fit, and else on two.</summary>
    private void Assign(string member, string sign, string value)
    {
        var line = $"{member}{sign} {value}";
        var length = line.Length - (line.LastIndexOf('\n') + 1);
        Line(length <= MaxWidth ? line : $"{member}{sign}\n{Statement}{value}");
    }

    private void Line(string text) => source.Append(text).Append('\n');

    [GeneratedRegex("[^A-Za-z0-9]+")]
    private static partial Regex Separators();
}
