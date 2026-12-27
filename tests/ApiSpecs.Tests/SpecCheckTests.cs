using System.Text.Json.Nodes;
using Xunit;

namespace ApiSpecs.Tests;

/// <summary>Plants one mistake at a time in a copy of the committed files.</summary>
public sealed class SpecCheckTests : IDisposable
{
    private const string UsersPath = "/v2/facts/{proj_id}/{env_id}/users";
    private const string ListUsers = "GET " + UsersPath;
    private const string CreateUser = "POST " + UsersPath;
    private const string CreateUserOnPdp = "POST /facts/users";
    private const string Excluded = "GET /v2/activity";
    private const string Forwarded = "ANY /facts/{full_path}";

    private readonly SpecsDirectory specs = new();

    public void Dispose() => specs.Dispose();

    private void AssertOnlyProblem(string expected) =>
        Assert.Contains(expected, Assert.Single(SpecCheck.Run(specs.Path)));

    private void AssertProblem(string expected) =>
        Assert.Contains(SpecCheck.Run(specs.Path), problem =>
            problem.Contains(expected, StringComparison.Ordinal)
        );

    private static JsonObject Row(JsonObject registry, string route) =>
        registry["api"]!
            .AsArray()
            .Concat(registry["pdp"]!.AsArray())
            .Select(row => row!.AsObject())
            .Single(row => row["route"]!.GetValue<string>() == route);

    private static JsonObject Method(JsonObject methods, string service, string method) =>
        methods["methods"]!
            .AsArray()
            .Select(row => row!.AsObject())
            .Single(row =>
                row["service"]!.GetValue<string>() == service
                && row["method"]!.GetValue<string>() == method
            );

    private void EditRow(string route, string key, string? value) =>
        specs.Edit("operations.json", registry =>
        {
            var row = Row(registry, route);
            row.Remove(key);
            if (value is not null)
            {
                row.Add(key, value);
            }
        });

    private static JsonObject ListUsersOf(JsonObject spec) =>
        spec["paths"]![UsersPath]!["get"]!.AsObject();

    [Fact]
    public void AcceptsTheCommittedFiles() => Assert.Empty(SpecCheck.Run(specs.Path));

    [Fact]
    public void ReportsAnOperationWithoutARow()
    {
        specs.Edit("operations.json", registry =>
            registry["api"]!.AsArray().Remove(Row(registry, Excluded))
        );
        AssertOnlyProblem($"Missing row: {Excluded} (list_activity_events, stable)");
    }

    [Fact]
    public void ReportsAnOperationThatIsNewInTheSpec()
    {
        specs.Refresh(spec =>
            spec["paths"]!["/v2/new"] = JsonNode.Parse(
                """{"get": {"operationId": "new", "tags": ["New (EAP)"]}}"""
            )
        );
        AssertOnlyProblem("Missing row: GET /v2/new (new, early-access)");
    }

    [Fact]
    public void ReportsAnOperationThatIsGoneFromTheSpec()
    {
        specs.Refresh(spec => spec["paths"]!.AsObject().Remove("/v2/audit-log-replay"));
        AssertOnlyProblem("Stale row: POST /v2/audit-log-replay is not in the api spec.");
    }

    [Fact]
    public void ReportsAReplyThatBecameAList()
    {
        specs.Refresh(spec =>
            ListUsersOf(spec)["responses"]!["200"]!["content"]!["application/json"]!["schema"] =
                JsonNode.Parse("""{"type": "array"}""")
        );
        AssertProblem($"{ListUsers}: reply is page, but the spec says list.");
    }

    [Theory]
    [InlineData("""{"type": "array", "items": {"type": "string"}}""", "says [string]")]
    [InlineData("""{"$ref": "#/components/schemas/UserUpdate"}""", "says UserUpdate")]
    [InlineData(null, "has none")]
    public void ReportsAnotherRequestBody(string? schema, string expected)
    {
        specs.Refresh(spec =>
        {
            var operation = spec["paths"]![UsersPath]!["post"]!.AsObject();
            if (schema is null)
            {
                operation.Remove("requestBody");
            }
            else
            {
                operation["requestBody"]!["content"]!["application/json"]!["schema"] =
                    JsonNode.Parse(schema);
            }
        });
        AssertOnlyProblem(
            $"{CreateUser}: sends is UserCreate, but the spec {expected}. Decide again."
        );
    }

    [Fact]
    public void ReportsARequestBodyInAnotherFormat()
    {
        specs.Refresh(spec =>
        {
            var body = spec["paths"]![UsersPath]!["post"]!["requestBody"]!["content"]!.AsObject();
            body.Remove("application/json", out var json);
            body["multipart/form-data"] = json;
        });
        AssertOnlyProblem("but the spec says multipart/form-data UserCreate. Decide again.");
    }

    [Fact]
    public void ReportsARequestBodyWhereThereWasNone()
    {
        specs.Refresh(spec =>
            spec["paths"]![$"{UsersPath}/{{user_id}}"]!["delete"]!["requestBody"] = JsonNode.Parse(
                """
                {"content": {"application/json": {
                  "schema": {"$ref": "#/components/schemas/UserUpdate"}}}}
                """
            )
        );
        AssertOnlyProblem("sends is missing, but the spec says UserUpdate. Decide again.");
    }

    [Fact]
    public void ReportsAnotherReply()
    {
        specs.Refresh(spec =>
            spec["paths"]![$"{UsersPath}/{{user_id}}"]!["get"]!["responses"]!["200"]!["content"]![
                "application/json"
            ]!["schema"] = JsonNode.Parse("""{"$ref": "#/components/schemas/TenantRead"}""")
        );
        AssertOnlyProblem("returns is UserRead, but the spec says TenantRead. Decide again.");
    }

    [Theory]
    [InlineData("search", """{"type": "array", "items": {"type": "string"}}""")]
    [InlineData("nickname", """{"type": "string"}""")]
    public void ReportsANewOrChangedParameter(string name, string schema)
    {
        specs.Refresh(spec =>
        {
            var parameters = ListUsersOf(spec)["parameters"]!.AsArray();
            parameters.RemoveAll(item => item!["name"]!.GetValue<string>() == name);
            parameters.Add(new JsonObject { ["in"] = "query", ["name"] = name });
            parameters[^1]!["schema"] = JsonNode.Parse(schema);
        });
        var form = Schemas.Form(JsonText.Parse(schema));
        AssertOnlyProblem($"query {name}: {form}");
    }

    [Fact]
    public void ReportsANewRequiredParameter()
    {
        specs.Refresh(spec =>
            ListUsersOf(spec)["parameters"]!
                .AsArray()
                .Add(JsonNode.Parse("""{"in": "query", "name": "tenant", "required": true}"""))
        );
        AssertProblem($"{ListUsers}: requires is missing, but the spec says query tenant.");
    }

    [Fact]
    public void ReportsAHeaderThatOnlyTheCloudPdpRequires()
    {
        EditRow("POST /allowed", "requires", null);
        AssertOnlyProblem("the spec says header Authorization, header X-Request-ID.");
    }

    [Fact]
    public void ReportsADuplicateRow()
    {
        specs.Edit("operations.json", registry =>
            registry["api"]!.AsArray().Add(Row(registry, Excluded).DeepClone())
        );
        AssertOnlyProblem($"Duplicate row: {Excluded}");
    }

    [Theory]
    [InlineData("status", null, "status is missing. Use covered or excluded.")]
    [InlineData("status", "done", "unknown status done. Use covered or excluded.")]
    [InlineData("id", "get_users", "id is get_users, but the spec says list_users.")]
    [InlineData("stage", "early-access", "stage is early-access, but the spec says stable.")]
    [InlineData("servedBy", "cloud", "servedBy is cloud, but the spec has none.")]
    [InlineData("reply", "list", "reply is list, but the spec says page.")]
    [InlineData("reply", null, "reply is missing, but the spec says page.")]
    [InlineData("requires", "query page", "requires is query page, but the spec has none.")]
    [InlineData("pageLimit", "50", "pageLimit is 50, but the spec says 100.")]
    [InlineData("pageLimit", null, "pageLimit is missing, but the spec says 100.")]
    [InlineData("reason", "operator", "only an excluded row has a reason.")]
    [InlineData("method", null, "give a service and a method, or noMethod with why.")]
    [InlineData("noMethod", "Why.", "give a service and a method, or noMethod with why.")]
    [InlineData("retry", null, "retry is missing. Use one of after-failure, after-refusal,")]
    [InlineData("retry", "always", "unknown retry always. Use one of after-failure,")]
    [InlineData("color", "red", "unknown key color.")]
    [InlineData("method", "ListEveryAsync", "Users.ListEveryAsync is not in methods.json.")]
    [InlineData("service", "User", "User.ListAsync is not in methods.json.")]
    [InlineData("method", "GetAsync", "methods.json says that Users.GetAsync sends GET ")]
    [InlineData("pdpRoute", "GET /facts/users", "GET /facts/users has no row under pdp.")]
    [InlineData("pdpRoute", CreateUserOnPdp, "pdpRoute can only be GET /facts/users.")]
    public void ReportsAWrongCoveredRow(string key, string? value, string expected)
    {
        EditRow(ListUsers, key, value);
        AssertOnlyProblem(expected);
    }

    [Theory]
    [InlineData("status", null, "status is missing. Use covered or excluded.")]
    [InlineData("reason", null, "reason must be a key of reasons.")]
    [InlineData("reason", "because", "reason must be a key of reasons.")]
    [InlineData("method", "ListAsync", "an excluded row only has a reason, not method.")]
    [InlineData("retry", "never", "an excluded row only has a reason, not retry.")]
    [InlineData("reply", "page", "an excluded row only has a reason, not reply.")]
    [InlineData("pageLimit", "100", "an excluded row only has a reason, not pageLimit.")]
    [InlineData("sends", "UserCreate", "an excluded row only has a reason, not sends.")]
    public void ReportsAWrongExcludedRow(string key, string? value, string expected)
    {
        EditRow(Excluded, key, value);
        AssertOnlyProblem(expected);
    }

    [Theory]
    [InlineData("noMethod", " ", "give a service and a method, or noMethod with why.")]
    [InlineData("retry", "never", "a row with noMethod has no retry.")]
    public void ReportsAWrongRowWithoutAMethod(string key, string value, string expected)
    {
        EditRow(Forwarded, key, value);
        AssertOnlyProblem(expected);
    }

    [Fact]
    public void ReportsARouteOfThePdpThatIsServedElsewhere()
    {
        EditRow("POST /allowed_url", "servedBy", "container+cloud");
        AssertOnlyProblem("servedBy is container+cloud, but the spec says container.");
    }

    [Theory]
    [InlineData("method", "UpdateAsync")]
    [InlineData("retry", "never")]
    public void AFactsRouteOfThePdpAgreesWithItsApiRoute(string key, string value)
    {
        EditRow(CreateUserOnPdp, key, value);
        AssertOnlyProblem(
            $"{CreateUserOnPdp}: service, method and retry must be those of " + $"{CreateUser}."
        );
    }

    [Fact]
    public void ReportsAFactsRouteOfThePdpThatNoApiRowNames()
    {
        EditRow(CreateUser, "pdpRoute", null);
        AssertOnlyProblem($"{CreateUserOnPdp}: name it as the pdpRoute of {CreateUser}.");
    }

    [Fact]
    public void ReportsAMethodWhoseOperationIsExcluded()
    {
        specs.Edit("methods.json", methods =>
            Method(methods, "Users", "ListAllAsync")["route"] = Excluded
        );
        AssertOnlyProblem($"Users.ListAllAsync sends {Excluded}, which no covered row has.");
    }

    [Fact]
    public void ReportsAMethodThatLeftTheTargetList()
    {
        specs.Edit("methods.json", methods =>
            methods["methods"]!.AsArray().Remove(Method(methods, "Users", "ListAsync"))
        );
        AssertOnlyProblem($"{ListUsers}: Users.ListAsync is not in methods.json.");
    }

    [Fact]
    public void ReportsAMethodThatIsListedTwice()
    {
        specs.Edit("methods.json", methods =>
            methods["methods"]!.AsArray().Add(Method(methods, "Permit", "Dispose").DeepClone())
        );
        AssertOnlyProblem("Permit.Dispose is listed twice in methods.json.");
    }

    [Theory]
    [InlineData("color", "red", "Permit.FilterObjectsAsync: unknown key color.")]
    [InlineData("method", "FilterObjects", "Permit.FilterObjects sends a request, so its name")]
    [InlineData("method", null, "methods.json has a row without a service and a method.")]
    public void ReportsAWrongMethod(string key, string? value, string expected)
    {
        specs.Edit("methods.json", methods =>
        {
            var row = Method(methods, "Permit", "FilterObjectsAsync");
            row.Remove(key);
            if (value is not null)
            {
                row.Add(key, value);
            }
        });
        AssertOnlyProblem(expected);
    }

    [Fact]
    public void ReportsAnUnusedReason()
    {
        specs.Edit("operations.json", registry => registry["reasons"]!["spare"] = "Not used.");
        AssertOnlyProblem("No row uses the reason spare.");
    }

    [Fact]
    public void ReportsANullableRequestFieldWithoutARecord()
    {
        specs.Edit("behaviour.json", behaviour => behaviour["nulls"]!.AsArray().RemoveAt(0));
        AssertOnlyProblem("is nullable in a request. Record what null does.");
    }

    [Fact]
    public void ReportsACorrectionThatTheSpecNoLongerNeeds()
    {
        specs.Refresh(spec =>
            spec["components"]!["schemas"]!["WebhookUpdate"]!["required"] = new JsonArray("url")
        );
        AssertOnlyProblem("Correction webhook-update-url is stale.");
    }

    [Fact]
    public void ReportsASpecEditedByHand()
    {
        specs.Edit("pdp-cloud.json", spec => spec["info"]!["title"] = "Edited");
        AssertOnlyProblem("pdp-cloud.json does not match its SHA-256");
    }

    [Fact]
    public void ReportsASpecWithoutASource()
    {
        specs.Edit("sources.json", sources => sources.Remove(PinnedSpecs.PdpCloud));
        AssertOnlyProblem("sources.json has no record of pdp-cloud.");
    }

    [Fact]
    public void ARefreshKeepsTheRecordWhenOnlyExamplesChanged()
    {
        var before = specs.Contents();
        specs.Refresh(spec => spec["info"]!["example"] = "new");
        Assert.Equal(before, specs.Contents());
    }

    [Fact]
    public void ARefreshRecordsWhatItPinned()
    {
        specs.Refresh(spec => spec["paths"]!.AsObject().Remove("/v2/audit-log-replay"));
        var source = JsonText.Read(specs.FileOf("sources.json"))[PinnedSpecs.ControlPlane]!;
        var pinned = File.ReadAllText(specs.FileOf("control-plane.json"));
        Assert.Equal("2026-01-01", source["fetched"]!.GetValue<string>());
        Assert.Equal(JsonText.Sha256(pinned), source["sha256"]!.GetValue<string>());
        Assert.Equal(263, source["operations"]!.GetValue<int>());
    }

    [Theory]
    [InlineData("""{"error": "maintenance"}""")]
    [InlineData("""{"openapi": "3.1.0", "paths": {}}""")]
    public void ARefreshRefusesADocumentThatIsNoSpec(string raw)
    {
        var before = specs.Contents();
        Assert.Throws<InvalidDataException>(() =>
            SpecRefresh.Pin(specs.Path, PinnedSpecs.PdpCloud, raw, new JsonObject(), "2026-01-01")
        );
        Assert.Equal(before, specs.Contents());
    }
}
