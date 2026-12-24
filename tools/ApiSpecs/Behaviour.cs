using System.Globalization;
using System.Text.Json.Nodes;

namespace ApiSpecs;

/// <summary>
/// Checks behaviour.json, the record of what the API and the PDP do where a spec does not say.
/// </summary>
/// <remarks>
/// A fact without a measurement must say what to check live. Each nullable field that a covered
/// request can hold needs a row that says what null does to it.
/// </remarks>
internal sealed class Behaviour
{
    private static readonly HashSet<string> FactKeys =
    [
        "id",
        "finding",
        "sources",
        "liveCheck",
        "correction",
    ];

    private readonly JsonObject sources;
    private readonly HashSet<string> correctionIds;
    private readonly List<string> problems = [];

    private Behaviour(JsonObject sources, HashSet<string> correctionIds)
    {
        this.sources = sources;
        this.correctionIds = correctionIds;
    }

    /// <param name="document">The content of behaviour.json.</param>
    /// <param name="spec">The corrected spec of the API.</param>
    /// <param name="routes">The routes of the API that the SDK covers.</param>
    /// <param name="correctionIds">The corrections that a fact can name.</param>
    public static List<string> Check(
        JsonObject document,
        JsonObject spec,
        HashSet<string> routes,
        HashSet<string> correctionIds
    )
    {
        if (
            !JsonText.HasExactly(document, "sources", "facts", "nulls")
            || document["sources"] is not JsonObject sources
        )
        {
            return ["behaviour.json must have exactly the keys sources, facts and nulls."];
        }
        var check = new Behaviour(sources, correctionIds);
        check.CheckSources();
        check.CheckFacts(document);
        check.CheckNulls(document, NullableRequestFields(spec, routes));
        return check.problems;
    }

    private static List<string> NullableRequestFields(JsonObject spec, HashSet<string> routes) =>
        [
            .. from name in Schemas.OfRequests(spec, routes)
            from property in Schemas.ShownProperties(Schemas.All(spec)[name]!.AsObject())
            where Schemas.IsNullable(property.Definition)
            select $"{name}.{property.Name}",
        ];

    private void CheckSources()
    {
        foreach (var (key, value) in sources)
        {
            if (
                value is not JsonObject source
                || !JsonText.HasExactly(source, "how", "what", "date")
            )
            {
                problems.Add($"Source {key} must have exactly the keys how, what and date.");
                continue;
            }
            if (JsonText.Member(source, "how") is not ("measured" or "reported" or "read"))
            {
                problems.Add($"Source {key}: how must be measured, reported or read.");
            }
            if (string.IsNullOrWhiteSpace(JsonText.Member(source, "what")))
            {
                problems.Add($"Source {key} needs what it is.");
            }
            if (
                !DateOnly.TryParseExact(
                    JsonText.Member(source, "date"),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out _
                )
            )
            {
                problems.Add($"Source {key}: date must be a day such as 2026-12-22.");
            }
        }
    }

    private void CheckFacts(JsonObject document)
    {
        var ids = new HashSet<string?>();
        foreach (var fact in JsonText.Objects(document, "facts"))
        {
            var id = JsonText.Member(fact, "id");
            var name = $"Fact {id}";
            foreach (var (key, _) in fact.Where(member => !FactKeys.Contains(member.Key)))
            {
                problems.Add($"{name}: unknown key {key}.");
            }
            if (!ids.Add(id))
            {
                problems.Add($"{name} is listed twice.");
            }
            if (id is null || string.IsNullOrWhiteSpace(JsonText.Member(fact, "finding")))
            {
                problems.Add($"{name} needs an id and a finding.");
            }
            CheckEvidence(fact, name);
            if (
                JsonText.Member(fact, "correction") is { } correction
                && !correctionIds.Contains(correction)
            )
            {
                problems.Add($"{name}: unknown correction {correction}.");
            }
        }
    }

    private void CheckEvidence(JsonObject fact, string name)
    {
        if (fact["sources"] is not JsonArray { Count: > 0 } names)
        {
            problems.Add($"{name} needs a source.");
            return;
        }
        var measured = false;
        foreach (var source in names)
        {
            measured |= CheckSource(name, source?.ToString());
        }
        if (!measured && !fact.ContainsKey("liveCheck"))
        {
            problems.Add($"{name}: no measurement supports it. Say what to check live.");
        }
    }

    /// <summary>
    /// Reports an unknown source, and returns whether the source is a measurement.
    /// </summary>
    private bool CheckSource(string name, string? source)
    {
        if (source is null || sources[source] is not JsonObject found)
        {
            problems.Add($"{name}: unknown source {source}.");
            return false;
        }
        return JsonText.Member(found, "how") == "measured";
    }

    private void CheckNulls(JsonObject document, List<string> expected)
    {
        var fields = new HashSet<string?>();
        foreach (var row in JsonText.Objects(document, "nulls"))
        {
            var field = JsonText.Member(row, "field");
            if (!fields.Add(field))
            {
                problems.Add($"{field} is listed twice.");
                continue;
            }
            if (field is null || !JsonText.HasExactly(row, "field", "null", "source"))
            {
                problems.Add($"{field} must have exactly the keys field, null and source.");
                continue;
            }
            if (!expected.Contains(field))
            {
                problems.Add($"{field} is not a nullable field of a request.");
            }
            if (JsonText.Member(row, "null") is not ("clears" or "ignored" or "rejected"))
            {
                problems.Add($"{field}: null must be clears, ignored or rejected.");
            }
            CheckSource(field, JsonText.Member(row, "source"));
        }
        foreach (var field in expected.Where(field => !fields.Contains(field)))
        {
            problems.Add($"{field} is nullable in a request. Record what null does.");
        }
    }
}
