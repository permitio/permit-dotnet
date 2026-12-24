using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using PermitSDK.Internal;

namespace PermitTests;

/// <summary>Reads and writes each generated model with the JSON of model-samples.json.</summary>
public partial class GeneratedModelTests
{
    /// <summary>These hold policies, which are no credentials and no personal data.</summary>
    private static readonly HashSet<string> Printed = ["conditions"];

    public static TheoryData<string> Replies() =>
        [.. ModelSample.All.Values.Where(sample => sample.IsReply).Select(sample => sample.Name)];

    public static TheoryData<string> Requests() =>
        [.. ModelSample.All.Values.Where(sample => sample.IsRequest).Select(sample => sample.Name)];

    /// <summary>Each field with any content, after its model.</summary>
    public static TheoryData<string, string> FieldsWithAnyContent()
    {
        var any = JsonNode.Parse("{\"n\": 9007199254740993, \"none\": null}");
        return FieldsWhere((_, value) => JsonNode.DeepEquals(value, any));
    }

    /// <summary>Each field of a request with any content, after its model.</summary>
    public static TheoryData<string, string> StoredFields()
    {
        Type[] any =
        [
            typeof(IReadOnlyDictionary<string, object?>),
            typeof(IReadOnlyList<IReadOnlyDictionary<string, object?>>),
        ];
        return
        [
            .. FieldsWhere((_, _) => true)
                .Where(row =>
                    any.Contains(
                        ModelSample.All[row.Data.Item1].PropertyOf(row.Data.Item2).PropertyType
                    )
                ),
        ];
    }

    /// <summary>
    /// Each text with the name of a person or a way to reach one, after its model.
    /// </summary>
    public static TheoryData<string, string> FieldsWithPersonalData() =>
        FieldsWhere(
            (field, value) =>
                Personal().IsMatch(field) && value?.GetValueKind() == JsonValueKind.String
        );

    /// <summary>Each field with an open enum, after its model.</summary>
    public static TheoryData<string, string> FieldsWithAnEnum() =>
        FieldsWhere(
            (field, value) =>
                value?.GetValueKind() == JsonValueKind.String && !Texts().IsMatch($"{value}")
        );

    [Theory]
    [MemberData(nameof(Replies))]
    public void A_reply_has_every_field(string name)
    {
        var sample = ModelSample.All[name];
        AssertJson(sample.Json, ModelSample.JsonOf(sample.Read(sample.Json)));
    }

    [Theory]
    [MemberData(nameof(Replies))]
    public void A_reply_without_a_required_field_is_refused(string name)
    {
        var sample = ModelSample.All[name];
        foreach (var field in sample.Required)
        {
            var json = sample.Json;
            json.Remove(field);
            var missing = Assert.Throws<JsonException>(() => sample.Read(json));
            Assert.Equal($"{name}.{field} is missing", missing.Message);

            json[field] = null;
            if (sample.Nullable.Contains(field))
            {
                Assert.Null(sample.PropertyOf(field).GetValue(sample.Read(json)));
            }
            else
            {
                var isNull = Assert.Throws<JsonException>(() => sample.Read(json));
                Assert.Equal($"{name}.{field} is null", isNull.Message);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Replies))]
    public void A_reply_can_leave_out_an_optional_field_or_say_null(string name)
    {
        var sample = ModelSample.All[name];
        var without = sample.Json;
        var withNull = sample.Json;
        foreach (var (field, _) in sample.Json.Where(field => !sample.Required.Contains(field.Key)))
        {
            without.Remove(field);
            withNull[field] = null;
        }
        var expected = ModelSample.JsonOf(sample.Read(without));
        AssertJson(expected, ModelSample.JsonOf(sample.Read(withNull)));
    }

    [Theory]
    [MemberData(nameof(Replies))]
    public void A_field_that_is_not_known_yet_is_ignored(string name)
    {
        var sample = ModelSample.All[name];
        var json = sample.Json;
        json["added_later"] = JsonNode.Parse("{\"a\": [1]}");
        AssertJson(sample.Json, ModelSample.JsonOf(sample.Read(json)));
    }

    [Theory]
    [MemberData(nameof(Replies))]
    public void A_reply_with_the_same_field_twice_is_refused(string name)
    {
        var sample = ModelSample.All[name];
        var json = sample.Json.ToJsonString();
        var twice = json[..^1] + "," + json[1..];
        var error = Assert.Throws<JsonException>(() => sample.Read(twice));
        Assert.Equal("the body has an object with the same name twice", error.Message);
    }

    [Theory]
    [MemberData(nameof(Replies))]
    public void A_reply_that_is_not_an_object_is_refused(string name)
    {
        foreach (var json in new[] { "null", "[]", "\"text\"", "{", "" })
        {
            Assert.Throws<JsonException>(() => ModelSample.All[name].Read(json));
        }
    }

    [Theory]
    [MemberData(nameof(Requests))]
    public void A_request_has_every_field(string name)
    {
        var sample = ModelSample.All[name];
        AssertJson(sample.Json, sample.Write(sample.Create(sample.Json)));
    }

    [Theory]
    [MemberData(nameof(Requests))]
    public void A_request_leaves_out_what_is_not_set(string name)
    {
        var sample = ModelSample.All[name];
        var set = sample.Json;
        foreach (var (field, _) in sample.Json.Where(field => !sample.Required.Contains(field.Key)))
        {
            set.Remove(field);
        }
        var written = sample.Write(sample.Create(set));
        if (sample.IsReply)
        {
            // A model for both starts with the values that a reply can leave out.
            foreach (var (field, _) in written.Where(field => !set.ContainsKey(field.Key)).ToList())
            {
                Assert.DoesNotContain(field, sample.Nullable);
                written.Remove(field);
            }
        }
        AssertJson(set, written);
    }

    [Theory]
    [MemberData(nameof(Requests))]
    public void A_request_without_a_required_value_is_refused(string name)
    {
        var sample = ModelSample.All[name];
        foreach (var field in sample.Required)
        {
            var json = sample.Json;
            json[field] = null;
            if (sample.Nullable.Contains(field))
            {
                AssertJson(json, sample.Write(sample.Create(json)));
            }
            else if (!sample.PropertyOf(field).PropertyType.IsValueType)
            {
                var error = Assert.Throws<ArgumentException>(() =>
                    sample.Write(sample.Create(json))
                );
                Assert.Equal($"{name}.{field} is null, and must have a value.", error.Message);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Requests))]
    public void A_request_can_clear_a_value(string name)
    {
        var sample = ModelSample.All[name];
        foreach (var field in sample.Clear)
        {
            var json = sample.Json;
            json.Remove(field);
            AssertJson(json, sample.Write(sample.Create(json)));

            var cleared = sample.Write(sample.Create(json, field));
            json[field] = null;
            AssertJson(json, cleared);

            var error = Assert.Throws<ArgumentException>(() =>
                sample.Write(sample.Create(sample.Json, field))
            );
            Assert.StartsWith(
                $"{name}.{field} has a value",
                error.Message,
                StringComparison.Ordinal
            );
        }
    }

    [Theory]
    [MemberData(nameof(StoredFields))]
    public void A_write_refuses_a_number_of_2_to_the_64(string name, string field)
    {
        var sample = ModelSample.All[name];
        var json = sample.Json;
        json[field] = JsonNode.Parse("{\"n\": 18446744073709551616}");
        var error = Assert.Throws<ArgumentException>(() => sample.Write(sample.Create(json)));
        Assert.Equal(
            $"{name}.{field} holds a number outside -2^63 to 2^64. Send it as a text.",
            error.Message
        );
    }

    [Theory]
    [MemberData(nameof(FieldsWithAnEnum))]
    public void An_enum_value_that_is_not_known_yet_keeps_its_text(string name, string field)
    {
        var sample = ModelSample.All[name];
        var json = sample.Json;
        json[field] = "added later";
        if (sample.IsReply)
        {
            AssertJson(json, ModelSample.JsonOf(sample.Read(json)));
        }
        if (sample.IsRequest)
        {
            AssertJson(json, sample.Write(sample.Create(json)));
        }
    }

    [Fact]
    public void Every_open_enum_is_in_that_test_or_in_a_list()
    {
        var types = FieldsWithAnEnum()
            .Select(row => ModelSample.All[row.Data.Item1].PropertyOf(row.Data.Item2).PropertyType)
            .Select(type => Nullable.GetUnderlyingType(type) ?? type)
            .ToHashSet();
        Assert.All(types, type => Assert.NotNull(type.GetConstructor([typeof(string)])));
        Assert.True(types.Count > 15, $"{types.Count}");
    }

    [Theory]
    [MemberData(nameof(Replies))]
    [MemberData(nameof(Requests))]
    public void The_text_of_a_model_has_no_credential(string name)
    {
        var sample = ModelSample.All[name];
        foreach (var model in ModelsOf(sample, sample.Json))
        {
            Assert.StartsWith($"{name} {{ ", $"{model}", StringComparison.Ordinal);
            Assert.DoesNotContain("a secret", $"{model}", StringComparison.Ordinal);
        }
    }

    [Theory]
    [MemberData(nameof(FieldsWithAnyContent))]
    public void The_text_of_a_model_has_any_content_only_for_a_policy(string name, string field)
    {
        var sample = ModelSample.All[name];
        var json = sample.Json;
        json[field] = JsonNode.Parse("{\"canary\": {\"list\": [\"canary\"]}}");
        var redacted = $"{sample.PropertyOf(field).Name} = [REDACTED]";
        foreach (var text in ModelsOf(sample, json).Select(model => $"{model}"))
        {
            Assert.Equal(
                Printed.Contains(field),
                text.Contains("canary", StringComparison.Ordinal)
            );
            Assert.NotEqual(
                Printed.Contains(field),
                text.Contains(redacted, StringComparison.Ordinal)
            );
        }
    }

    [Theory]
    [MemberData(nameof(FieldsWithPersonalData))]
    public void The_text_of_a_model_has_no_personal_data(string name, string field)
    {
        var sample = ModelSample.All[name];
        var json = sample.Json;
        json[field] = "canary@example.com";
        foreach (var text in ModelsOf(sample, json).Select(model => $"{model}"))
        {
            Assert.DoesNotContain("canary", text, StringComparison.Ordinal);
            Assert.Contains(
                $"{sample.PropertyOf(field).Name} = [REDACTED]",
                text,
                StringComparison.Ordinal
            );
        }
    }

    [Fact]
    public void These_tests_plant_a_value_in_each_field_that_needs_it()
    {
        Assert.Equal(
            [
                "additional_info",
                "attributes",
                "conditions",
                "context",
                "environment_object",
                "input",
                "organization_object",
                "pdp_config_object",
                "project_object",
                "raw_data",
                "result",
                "settings",
                "type_attributes",
            ],
            NamesOf(FieldsWithAnyContent())
        );
        Assert.Equal(
            [
                "email",
                "first_name",
                "last_name",
                "requesting_user_email",
                "requesting_user_first_name",
                "requesting_user_last_name",
                "user_email",
                "user_name",
            ],
            NamesOf(FieldsWithPersonalData())
        );
    }

    [Fact]
    public void A_body_with_only_a_list_has_each_item()
    {
        var methods = typeof(ListBodies).GetMethods(BindingFlags.Static | BindingFlags.Public);
        Assert.NotEmpty(methods);
        foreach (var method in methods)
        {
            var type = method.GetParameters()[1].ParameterType.GetGenericArguments()[0];
            var sample = ModelSample.All.GetValueOrDefault(type.Name);
            var items = Array.CreateInstance(type, 1);
            items.SetValue(sample?.Create(sample.Json) ?? "text", 0);

            var body = PermitJson.Write(items, (json, list) => method.Invoke(null, [json, list]));

            var list = Assert
                .Single(JsonNode.Parse(Encoding.UTF8.GetString(body))!.AsObject())
                .Value;
            AssertJson(sample?.Json ?? (JsonNode)"text", Assert.Single(list!.AsArray()));
        }
    }

    private static TheoryData<string, string> FieldsWhere(Func<string, JsonNode?, bool> condition)
    {
        var fields = new TheoryData<string, string>();
        foreach (var sample in ModelSample.All.Values)
        {
            foreach (
                var (field, _) in sample.Json.Where(field => condition(field.Key, field.Value))
            )
            {
                fields.Add(sample.Name, field);
            }
        }
        return fields;
    }

    private static IEnumerable<string> NamesOf(TheoryData<string, string> fields) =>
        fields.Select(row => row.Data.Item2).Distinct().Order(StringComparer.Ordinal);

    private static IEnumerable<object> ModelsOf(ModelSample sample, JsonObject json)
    {
        if (sample.IsReply)
        {
            yield return sample.Read(json);
        }
        if (sample.IsRequest)
        {
            yield return sample.Create(json);
        }
    }

    private static void AssertJson(JsonNode? expected, JsonNode? actual) =>
        Assert.True(
            JsonNode.DeepEquals(expected, actual),
            $"Expected {expected?.ToJsonString()}\nActual   {actual?.ToJsonString()}"
        );

    [GeneratedRegex("mail$|phone|picture|avatar|(first|last|full|user)_name")]
    private static partial Regex Personal();

    /// <summary>The samples of texts, credentials and times.</summary>
    [GeneratedRegex("^(text|a secret|2026-.*)$")]
    private static partial Regex Texts();
}
