using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Xunit;

namespace ApiSpecs.Tests;

/// <summary>Plants one change at a time in the committed files.</summary>
public partial class ModelGeneratorTests
{
    private const string Text = """{"type": "string"}""";
    private const string AnyObject = """{"type": "object"}""";
    private const string List = """{"type": "array", "items": {"type": "string"}}""";
    private const string Texts =
        """{"type": "object", "additionalProperties": {"type": "string"}}""";

    private static readonly string Committed = Path.Combine(AppContext.BaseDirectory, "api-specs");
    private static readonly JsonObject CorrectedSpec = LoadSpec();

    private readonly JsonObject spec = CorrectedSpec.DeepClone().AsObject();
    private readonly DecisionFiles files = DecisionFiles.Read(Committed);

    [Fact]
    public void TheCommittedFilesHaveNoProblemAndGiveTheSameTextAgain()
    {
        var generated = Generate();
        Assert.Contains($"{ModelGenerator.Models}UserRead.g.cs", generated.Keys);
        Assert.Contains(RouteWriter.File, generated.Keys);
        Assert.Equal(generated, Generate());
    }

    [Fact]
    public void ARenamedSchemaDoesNotRenameTheClass()
    {
        var schemas = Schemas.All(spec);
        var schema = schemas["UserRead"];
        schemas.Remove("UserRead");
        schemas["UserOut"] = schema;
        Schemas.Redirect(spec, "UserRead", "UserOut");
        AssertProblem("The schema UserOut has no row in models.json.");
        AssertProblem("models.json has a row for UserRead in models, which no model uses.");
    }

    [Theory]
    [InlineData("APIUser")]
    [InlineData("UserID")]
    [InlineData("UserIDRead")]
    [InlineData("PDPs")]
    public void AClassNameWritesAnAcronymAsAWord(string name)
    {
        ModelRow("UserRead")["class"] = name;
        AssertProblem($"write the acronym in {name} as a word");
    }

    [Fact]
    public void TheClassNameOfAFieldWritesAnAcronymAsAWord()
    {
        FieldRow("MappingRule.url_type")["class"] = "MappingRuleURLType";
        AssertProblem("write the acronym in MappingRuleURLType as a word");
    }

    [Fact]
    public void AWordOfOneLetterIsNoAcronym()
    {
        ModelRow("UserRead")["class"] = "UserARead";
        AssertSource("UserARead", "public sealed record UserARead");
    }

    [Fact]
    public void AClassNameIsUsedOnce()
    {
        ModelRow("UserRead")["class"] = "UserCreate";
        AssertProblem("uses the class UserCreate twice");
    }

    [Fact]
    public void TheClassOfAFieldIsNotThatOfASchema()
    {
        foreach (var field in new[] { "MappingRule.url_type", "MappingRuleUpdate.url_type" })
        {
            FieldRow(field)["class"] = "UserRole";
        }
        AssertProblem("models.json uses the class UserRole twice");
    }

    [Fact]
    public void APropertyNameIsUsedOnceAndDiffersFromItsClass()
    {
        files.Models["names"]!["UserRead.key"] = "Id";
        AssertProblem("UserRead cannot have a member with the name Id.");
        files.Models["names"]!["UserRead.key"] = "UserRead";
        AssertProblem("UserRead cannot have a member with the name UserRead.");
    }

    [Theory]
    [InlineData("active", "ACTIVE", "Active")]
    [InlineData("active", "value", "Value")]
    [InlineData("active", "2fa", "2fa")]
    public void TheNamesOfEnumValuesAreUsedOnce(string first, string second, string name)
    {
        Schema("UserStatus")["enum"] = new JsonArray(first, second);
        AssertProblem($"UserStatus cannot have a member with the name {name}.");
    }

    [Theory]
    [InlineData("[1, 2]")]
    [InlineData("""["string", null]""")]
    [InlineData("[]")]
    public void AnEnumHoldsOnlyTexts(string values)
    {
        Schema("AttributeType")["enum"] = JsonNode.Parse(values);
        AssertProblem("AttributeType is not a list of texts any more");
    }

    [Theory]
    [InlineData(Text)]
    [InlineData("""{"$ref": "#/components/schemas/AttributeType"}""")]
    [InlineData("""{"type": "string", "enum": [1]}""")]
    public void AnEnumOfAFieldHoldsOnlyTexts(string definition)
    {
        Plant("MappingRule", "url_type", definition);
        AssertProblem("MappingRule.url_type is not a list of texts any more");
    }

    [Fact]
    public void SchemasWithTheSameFieldsCanShareAClass()
    {
        var generated = Generate();
        Assert.Contains($"{ModelGenerator.Models}AccessRequestRead.g.cs", generated.Keys);
        Assert.DoesNotContain($"{ModelGenerator.Models}AccessRequestApproved.g.cs", generated.Keys);
    }

    [Theory]
    [InlineData("added", Text)]
    [InlineData("project_id", """{"type": "integer"}""")]
    [InlineData("project_id", """{"anyOf": [{"type": "string"}, {"type": "null"}]}""")]
    public void SchemasWithOtherFieldsCannotShareAClass(string field, string definition)
    {
        Plant("AccessRequestApproved", field, definition);
        AssertProblem($"AccessRequestApproved and AccessRequestRead differ in [{field}]");
    }

    [Fact]
    public void SchemasThatNeedOtherFieldsCannotShareAClass()
    {
        var required = Schema("AccessRequestApproved")["required"]!.AsArray();
        var field = required[0]!.GetValue<string>();
        required.RemoveAt(0);
        AssertProblem($"AccessRequestApproved and AccessRequestRead differ in [{field}]");
    }

    [Fact]
    public void EnumsWithOtherValuesCannotShareAClass()
    {
        var row = ModelRow("UserInviteStatus");
        row.Remove("class");
        row["as"] = "same";
        row["of"] = "UserStatus";
        Schema("UserInviteStatus")["enum"] = Schema("UserStatus")["enum"]!.DeepClone();
        AssertSource("UserInviteRead", "public UserStatus Status { get; init; }");

        Schema("UserInviteStatus")["enum"]!.AsArray().Add("added");
        AssertProblem("UserInviteStatus and UserStatus differ in [enum]");
    }

    [Fact]
    public void ADescriptionDoesNotKeepSchemasApart()
    {
        Property("AccessRequestApproved", "project_id")["description"] = "Another text";
        AssertSource("AccessRequestRead", "public sealed record AccessRequestRead");
    }

    [Fact]
    public void ASharedClassCanHaveAFieldThatOnlySomeCallsReturn()
    {
        AssertSource("EnvironmentRead", "public string? EmailConfiguration { get; init; }");
        AssertSource(
            "EnvironmentRead",
            "Only <c>permit.Environments.GetAsync</c>, <c>permit.Environments.ListAllAsync</c> and "
                + "<c>permit.Environments.ListAsync</c> return it."
        );
        AssertSource("EnvironmentRead", "Optional(\"email_configuration\", JsonInput.Text)");
    }

    [Fact]
    public void AFieldThatOnlySomeCallsReturnHasNoDefault()
    {
        FieldRow("EnvironmentRead.email_configuration")["form"] = "string";
        Plant(
            "EnvironmentReadWithEmailConfig",
            "email_configuration",
            """{"type": "string", "default": "none"}"""
        );
        AssertSource("EnvironmentRead", "\"none\"", isThere: false);
    }

    [Fact]
    public void TheFieldThatOnlySomeCallsReturnIsNamed()
    {
        ModelRow("EnvironmentReadWithEmailConfig").Remove("adds");
        AssertProblem("differ in [email_configuration]");
    }

    [Fact]
    public void AFieldThatEveryCallReturnsIsNotNamed()
    {
        var field = Property("EnvironmentReadWithEmailConfig", "email_configuration");
        Plant("EnvironmentRead", "email_configuration", field.ToJsonString());
        AssertProblem("differ in [email_configuration]");
    }

    [Fact]
    public void ASharedClassNeedsAClass()
    {
        ModelRow("AccessRequestApproved")["of"] = "AccessRequestDenied";
        AssertProblem("AccessRequestApproved shares the class of AccessRequestDenied, which has");
    }

    [Fact]
    public void ASharedSchemaThatIsGoneIsAProblem()
    {
        ModelRow("AccessRequestApproved")["schema"] = "AccessRequestGone";
        AssertProblem("a row for AccessRequestGone in models, which no model uses.");
    }

    [Fact]
    public void ANameCanApplyToOneModel()
    {
        Plant("UserRead", "env", Text);
        AssertSource("ApiKeyRead", "public EnvironmentRead? Environment { get; init; }");
        AssertSource("UserRead", "public string? Env { get; init; }");
        AssertSource("OperationApprovalRead", "public OperationApprovalDetails Details");
    }

    [Fact]
    public void ANoteSaysWhatTheSpecDoesNot()
    {
        files.Models["notes"]!["UserRead"] = "Use `Key` here.";
        files.Models["notes"]!["UserRead.key"] = "A note.";
        Property("UserRead", "key")["description"] = "The text of the spec.";
        AssertSource("UserRead", "<remarks>Use <c>Key</c> here.</remarks> public sealed record");
        AssertSource(
            "UserRead",
            "<summary>A note.</summary> <remarks>The text of the spec.</remarks> public string Key"
        );
    }

    [Fact]
    public void ADeprecatedFieldHasANote()
    {
        Property("UserRead", "key")["deprecated"] = true;
        AssertProblem("UserRead.key is deprecated.");
        files.Models["notes"]!["UserRead.key"] = "Use `Id`.";
        AssertSource("UserRead", "<summary>Use <c>Id</c>.</summary>");
        files.Models["notes"]!.AsObject().Remove("UserRead.roles");
        AssertProblem("UserRead.roles is deprecated.");
    }

    [Fact]
    public void ANoteNamesOnlyWhatExists()
    {
        files.Models["notes"]!["UserRead.gone"] = "Use `permit.Users.GoneAsync`.";
        AssertProblem("models.json has a row for UserRead.gone in notes, which no model uses.");
        AssertProblem(
            "the note for UserRead.gone names permit.Users.GoneAsync, which is not in methods.json."
        );
    }

    [Fact]
    public void TheClassOfAnObjectThatTheClientReadsNamesItsCalls() =>
        AssertSource("ResourceRoleRead", "<c>permit.ResourceRoles.GetAncestorsAsync</c>");

    [Theory]
    [InlineData("client_token")]
    [InlineData("api_key")]
    [InlineData("session_cookie")]
    [InlineData("password")]
    [InlineData("auth_url")]
    [InlineData("clientSecret")]
    [InlineData("accessToken")]
    [InlineData("authURL")]
    [InlineData("signing_key")]
    [InlineData("encryptionKey")]
    [InlineData("ssh_keys")]
    [InlineData("connection_string")]
    [InlineData("dsn")]
    [InlineData("jwt")]
    [InlineData("passphrase")]
    [InlineData("db_pwd")]
    [InlineData("otp")]
    [InlineData("recovery_codes")]
    [InlineData("webhook")]
    [InlineData("redirectUri")]
    public void AFieldThatCanHoldACredentialNeedsADecision(string field)
    {
        Plant("UserRead", field, Text);
        AssertProblem($"UserRead.{field} can hold a credential");
    }

    [Theory]
    [InlineData("""{"type": "string", "format": "password"}""")]
    [InlineData("""{"type": "string", "writeOnly": true}""")]
    [InlineData("""{"anyOf": [{"type": "string", "format": "password"}, {"type": "null"}]}""")]
    [InlineData("""{"type": "array", "items": {"type": "string", "writeOnly": true}}""")]
    public void TheSpecCanSayThatAFieldIsACredential(string definition)
    {
        Plant("UserRead", "code", definition);
        AssertProblem("UserRead.code can hold a credential");
    }

    [Theory]
    [InlineData("contact_email")]
    [InlineData("invited_by_first_name")]
    [InlineData("full_name")]
    [InlineData("nickname")]
    [InlineData("username")]
    [InlineData("member_name")]
    [InlineData("phone")]
    [InlineData("avatar")]
    [InlineData("picture")]
    [InlineData("address")]
    [InlineData("birth_date")]
    [InlineData("name")]
    [InlineData("firstName")]
    [InlineData("lastname")]
    [InlineData("workEmail")]
    [InlineData("surname")]
    [InlineData("ssn")]
    [InlineData("national_id")]
    [InlineData("passport_number")]
    [InlineData("dob")]
    [InlineData("tel")]
    [InlineData("street1")]
    [InlineData("city")]
    [InlineData("clientIP")]
    [InlineData("contacts")]
    public void AFieldThatCanHoldPersonalDataNeedsADecision(string field)
    {
        Plant("UserRead", field, Text);
        AssertProblem($"UserRead.{field} can hold personal data. Give *.{field} a row");
    }

    [Fact]
    public void APartOfAWordAndTheNameOfAThingNeedNoDecision()
    {
        foreach (var field in new[] { "zip", "hotel", "capacity", "adsnap", "contacted" })
        {
            Plant("ResourceRead", field, Text);
        }
        AssertSource("ResourceRead", ".Add(\"Hotel\", Hotel)");
        AssertSource("TenantRead", ".Add(\"Name\", Name)");
        AssertSource("RoleRead", ".Add(\"Name\", Name)");
    }

    [Fact]
    public void ABooleanNeedsNoDecision()
    {
        Plant("ResourceRead", "email_verified", """{"type": "boolean"}""");
        Plant(
            "ResourceRead",
            "has_password",
            """{"anyOf": [{"type": "boolean"}, {"type": "null"}]}"""
        );
        AssertSource("ResourceRead", ".Add(\"EmailVerified\", EmailVerified)");
        AssertSource("ResourceRead", ".Add(\"HasPassword\", HasPassword)");
    }

    [Fact]
    public void ADecisionAppliesToTheNameInEveryModel()
    {
        Plant("TenantRead", "email", Text);
        Plant("TenantRead", "settings", AnyObject);
        AssertSource("TenantRead", ".Redact(\"Email\", Email)");
        AssertSource("TenantRead", ".Redact(\"Settings\", Settings)");
        AssertSource("ConditionSetRead", ".Add(\"Conditions\", Conditions)");
    }

    [Theory]
    [InlineData("ApiKeyRead", "Secret? Secret")]
    [InlineData("ElementsLogin", "Secret? Token")]
    [InlineData("ProxyConfigRead", "ProxyConfigSecret? Secret")]
    public void ACredentialHasATypeThatDoesNotShowIt(string name, string property) =>
        AssertSource(name, $"public {property} {{ get; init; }}");

    [Theory]
    [InlineData("{}")]
    [InlineData(AnyObject)]
    [InlineData("""{"type": "array", "items": {"type": "object"}}""")]
    [InlineData("""{"anyOf": [{"type": "object"}, {"type": "null"}]}""")]
    [InlineData(Texts)]
    [InlineData($$"""{"type": "array", "items": {{Texts}}}""")]
    [InlineData($$"""{"type": "array", "items": {{List}}}""")]
    [InlineData($$"""{"type": "object", "additionalProperties": {{Texts}}}""")]
    [InlineData($$"""{"type": "object", "additionalProperties": {{List}}}""")]
    public void AFieldWithAnyContentNeedsADecision(string definition)
    {
        Plant("UserRead", "extras", definition);
        AssertProblem("UserRead.extras can hold any content");
    }

    [Fact]
    public void AListOfTextsNeedsNoDecision()
    {
        Plant("UserRead", "labels", List);
        AssertSource("UserRead", ".Add(\"Labels\", Labels)");
    }

    [Theory]
    [InlineData("omitted")]
    [InlineData("shown")]
    public void ADecisionForEveryModelIsToRedact(string kind)
    {
        FieldRow("*.settings")["as"] = kind;
        AssertProblem("models.json has an invalid field");
    }

    [Theory]
    [InlineData("names", "UserRead")]
    [InlineData("spelling", "UserRead.key")]
    [InlineData("notes", "env_id")]
    [InlineData("notes", "AccessRequestApproved")]
    [InlineData("notes", "AuditLogModel.reason")]
    public void ARowIsUsedInItsOwnPart(string part, string key)
    {
        files.Models[part]![key] = "Nobody sees this.";
        AssertProblem($"models.json has a row for {key} in {part}, which no model uses.");
    }

    /// <summary>The notes of these fields say what the API does without them.</summary>
    [Theory]
    [InlineData("APIKeyCreate", "access_level", "\"admin\"")]
    [InlineData("APIKeyCreate", "object_type", "\"env\"")]
    [InlineData("APIKeyCreate", "owner_type", "\"member\"")]
    [InlineData("ConditionSetCreate", "type", "\"userset\"")]
    [InlineData("JwksConfig", "ttl", "600")]
    public void ANoteNamesTheDefaultOfTheSpec(string schema, string field, string expected)
    {
        Assert.NotNull(files.Models["notes"]![$"{schema}.{field}"]);
        Assert.Equal(expected, Property(schema, field)["default"]!.ToJsonString());
    }

    [Fact]
    public void ADecisionThatNoFieldNeedsIsAProblem()
    {
        FieldRow("*.settings")["field"] = "*.setting";
        AssertProblem("models.json has a row for *.setting in fields, which no model uses.");
    }

    [Theory]
    // Shown.
    [InlineData("EnvironmentRead", "email_configuration")]
    [InlineData("ProxyConfigRead", "auth_mechanism")]
    [InlineData("ConditionSetRead", "conditions")]
    // A credential, with and without a class of its own.
    [InlineData("ProxyConfigRead", "secret")]
    [InlineData("APIKeyRead", "secret")]
    // Left out.
    [InlineData("AuditLogModel", "reason")]
    // A list of values.
    [InlineData("MappingRule", "url_type")]
    public void ADecisionHoldsOnlyForTheFormOfItsRow(string schema, string field)
    {
        Plant(schema, field, Texts);
        AssertProblem($"{schema}.{field} is {{string}} now");
    }

    [Theory]
    [InlineData("WebhookCreateWithElements", "type", "'elements' | 'audit'")]
    [InlineData("MappingRule", "url_type", "'elements' | 'audit'")]
    public void TheFormOfAFieldNamesItsValues(string schema, string field, string form)
    {
        Plant(schema, field, """{"type": "string", "enum": ["elements", "audit"]}""");
        AssertProblem($"{schema}.{field} is {form} now");
    }

    [Fact]
    public void AnEnumOfAFieldCannotGetASecondForm()
    {
        Property("MappingRule", "url_type")["anyOf"]!.AsArray().Add(JsonNode.Parse(AnyObject));
        AssertProblem("MappingRule.url_type is 'regex' | null | {any} now");
    }

    [Fact]
    public void AnOmittedSchemaKeepsItsForm()
    {
        Schema("AuditLogSortKey")["enum"]!.AsArray().Add("duration");
        AssertProblem("AuditLogSortKey is 'None' | 'timestamp' | 'duration' now");
    }

    [Theory]
    [InlineData("""{"type": "string", "format": "password"}""")]
    [InlineData("""{"type": "string", "writeOnly": true}""")]
    public void AFieldIsNotShownOnceTheSpecCallsItAPassword(string definition)
    {
        Plant("EnvironmentRead", "email_configuration", definition);
        AssertProblem("EnvironmentRead.email_configuration is password now");
    }

    [Theory]
    [InlineData("relations")]
    [InlineData("conditions")]
    public void AFieldIsShownOnlyInTheModelOfItsRow(string field)
    {
        Plant("UserRead", field, AnyObject);
        AssertProblem($"UserRead.{field} can hold any content");
    }

    [Theory]
    [InlineData("ProxyConfigRead.auth_mechanism")]
    [InlineData("APIKeyRead.secret")]
    [InlineData("MappingRule.url_type")]
    [InlineData("AuditLogModel.reason")]
    public void ARowThatDependsOnTheFormHasIt(string field)
    {
        FieldRow(field).Remove("form");
        AssertProblem("models.json has an invalid field");
    }

    [Fact]
    public void AnOmittedSchemaHasItsForm()
    {
        ModelRow("AuditLogSortKey").Remove("form");
        AssertProblem("models.json: a model needs a schema");
    }

    [Fact]
    public void ARowOfAFieldNeedsAUseAndAReason()
    {
        FieldRow("PDPConfigRead.client_secret").Remove("reason");
        AssertProblem("PDPConfigRead.client_secret needs a reason");
        Schema("APIKeyRead")["properties"]!.AsObject().Remove("secret");
        AssertProblem("a row for APIKeyRead.secret in fields, which no model uses");
    }

    [Fact]
    public void AnOmittedFieldBringsNoClass()
    {
        AssertSource("ApiKeyRead", "created_by_member", isThere: false);
        AssertSource("PdpConfigRead", "client_secret", isThere: false);
        Assert.DoesNotContain($"{ModelGenerator.Models}OrgMemberRead.g.cs", Generate().Keys);
    }

    [Fact]
    public void AnEnumThatOnlyAQueryParameterUsesGetsAClass()
    {
        AssertSource("AuditLogQueryType", "Sent by <c>permit.AuditLogs.ListAsync</c>.");
        AssertSource(
            "AuditLogQueryType",
            "AuditLogQueryType GetUserPermissions { get; } = new(\"get_user_permissions\");"
        );
    }

    [Fact]
    public void ASchemaOfAQueryParameterNeedsADecision()
    {
        files.Models["models"]!.AsArray().Remove(ModelRow("AuditLogQueryType"));
        AssertProblem("The schema AuditLogQueryType has no row");
    }

    [Theory]
    [InlineData("AuditLogSortKey")]
    [InlineData("UserLoginRequestInput")]
    public void ASchemaWithoutAClassHasAReason(string schema)
    {
        Assert.DoesNotContain($"{ModelGenerator.Models}{schema}.g.cs", Generate().Keys);
        ModelRow(schema).Remove("reason");
        AssertProblem($"{schema} needs a reason");
    }

    [Fact]
    public void ABodyCannotHoldAnOmittedSchema()
    {
        var row = ModelRow("UserRead");
        row.Remove("class");
        row["as"] = "omitted";
        row["form"] = "any";
        row["reason"] = "a test";
        AssertProblem("UserRead is omitted, and a request or a reply holds it");
    }

    [Fact]
    public void ABodyWithOnlyAListGetsAWriterAndNoClass()
    {
        var generated = Generate();
        Assert.DoesNotContain(
            $"{ModelGenerator.Models}UserCreateBulkOperation.g.cs",
            generated.Keys
        );
        Assert.Contains(
            "void UserCreateBulkOperation(JsonOutput json, IReadOnlyList<UserCreate> items)",
            generated[ModelGenerator.ListBodies],
            StringComparison.Ordinal
        );
        AssertSource("RoleCreateBulk", "Sent by <c>permit.Roles.BulkReplaceAsync</c>.");
    }

    [Fact]
    public void ABodyWithOnlyAListCannotGetAnotherField()
    {
        Plant("UserCreateBulkOperation", "dry_run", Text);
        AssertProblem("UserCreateBulkOperation is not a request body with one list");
    }

    [Fact]
    public void ABodyWithOnlyAListCannotMakeItOptional()
    {
        Schema("UserCreateBulkOperation").Remove("required");
        AssertProblem("UserCreateBulkOperation is not a request body with one list");
    }

    [Fact]
    public void AReplyIsNotABodyWithOnlyAList()
    {
        var row = ModelRow("UserRead");
        row.Remove("class");
        row["as"] = "list";
        AssertProblem("UserRead is not a request body with one list");
    }

    [Theory]
    [InlineData("UserLoginRequestInput", "extra", Text)]
    [InlineData("APIKeyScopeRead", "extra", Text)]
    [InlineData("APIKeyScopeRead", "environment_id", Texts)]
    [InlineData("RoleList", "roles", Texts)]
    public void ASchemaThatTheClientHandlesKeepsItsFields(
        string schema,
        string field,
        string definition
    )
    {
        Plant(schema, field, definition);
        AssertProblem($"{schema} has other fields now");
    }

    [Theory]
    [InlineData("next_token", Text)]
    [InlineData("data", AnyObject)]
    [InlineData("total_count", Text)]
    public void APageHasOnlyItsItemsAndCounts(string field, string definition)
    {
        Plant("PaginatedResult_UserRead_", field, definition);
        AssertProblem("PaginatedResult_UserRead_ is not a list with its counts any more");
    }

    [Fact]
    public void AnEmptyResultThatGetsFieldsNeedsAClass()
    {
        Schema("UserCreateBulkOperationResult")["properties"] = new JsonObject();
        Plant("UserCreateBulkOperationResult", "created", Text);
        AssertProblem("UserCreateBulkOperationResult has fields now");
    }

    [Fact]
    public void OnlyAFieldThatNullClearsCanBeCleared()
    {
        AssertSource("UserUpdate", "public bool ClearEmail { get; init; }");
        AssertSource("UserCreate", "Clear", isThere: false);
        JsonText
            .Objects(files.Behaviour, "nulls")
            .Single(row => JsonText.Member(row, "field") == "UserUpdate.email")["null"] = "ignored";
        AssertSource("UserUpdate", "ClearEmail", isThere: false);
    }

    [Fact]
    public void TheSdkCanLeaveOutAWayToClear()
    {
        AssertSource("JwksConfig", "public long? Ttl { get; init; }");
        AssertSource("JwksConfig", "ClearTtl", isThere: false);
        files.Models["fields"]!.AsArray().Remove(FieldRow("JwksConfig.ttl"));
        files.Models["notes"]!["JwksConfig.ClearTtl"] = "Sends null.";
        AssertSource("JwksConfig", "public bool ClearTtl { get; init; }");
    }

    [Fact]
    public void OnlyAFieldThatNullClearsNeedsARowAgainstIt()
    {
        FieldRow("JwksConfig.ttl")["field"] = "UserCreate.email";
        AssertProblem("UserCreate.email is not cleared by null, so it needs no row for that.");
    }

    [Fact]
    public void ARowAgainstAWayToClearNeedsAReason()
    {
        FieldRow("JwksConfig.ttl").Remove("reason");
        AssertProblem("JwksConfig.ttl needs a reason");
    }

    [Fact]
    public void ARowAgainstAWayToClearDoesNotDecideAboutACredential()
    {
        Property("JwksConfig", "ttl")["format"] = "password";
        AssertProblem("JwksConfig.ttl can hold a credential");
    }

    [Theory]
    [InlineData("UserUpdate", "email", "Email", true)]
    [InlineData("ResourceReplace", "description", "Description", true)]
    // Also a part of requests that create something.
    [InlineData("ActionBlockEditable", "description", "Description", false)]
    [InlineData("JwksConfig", "issuer", "Issuer", false)]
    public void OnlyAnUpdateSaysThatNullChangesNothing(
        string name,
        string words,
        string property,
        bool isUpdate
    )
    {
        AssertSource(name, $"<summary>Removes the {words}.");
        AssertSource(name, $"A null <see cref=\"{property}\"/> alone changes nothing.", isUpdate);
    }

    [Fact]
    public void ACreateHasNothingToRemove()
    {
        AssertSource("ProxyConfigCreate", "Removes", isThere: false);
        AssertSource("ProxyConfigCreate", "Null removes the value.", isThere: false);
        AssertSource("ProxyConfigCreate", "Null stands for no value.");
    }

    [Theory]
    [InlineData("UserUpdate", "email", "ClearEmail", "\"x\"")]
    [InlineData("JwksConfig", "issuer", "ClearIssuer", "\"x\"")]
    [InlineData("UserUpdate", "attributes", "ClearAttributes", "{\"a\":1}")]
    public void AFieldWithADefaultNeedsANoteForItsClear(
        string name,
        string field,
        string clear,
        string value
    )
    {
        Property(name, field)["default"] = JsonNode.Parse(value);
        AssertProblem(
            $"{name}.{clear} is for a field with the default {value}. Give it a note in "
                + "models.json that says what the API does when the field is left out."
        );
        files.Models["notes"]![$"{name}.{clear}"] = "Removes it. Left out, it stays.";
        AssertSource(name, "<summary>Removes it. Left out, it stays.</summary>");
    }

    [Fact]
    public void ANoteReplacesTheTextOfAPropertyThatClears()
    {
        files.Models["notes"]!["UserUpdate.ClearEmail"] = "Takes the address away.";
        AssertSource(
            "UserUpdate",
            "<summary>Takes the address away.</summary> public bool ClearEmail { get; init; }"
        );
        files.Models["notes"]!["UserUpdate.ClearKey"] = "Nobody sees this.";
        AssertProblem("a row for UserUpdate.ClearKey in notes, which no model uses");
    }

    [Theory]
    [InlineData("GroupRoleRead", true)]
    [InlineData("GroupUserRead", true)]
    [InlineData("ElementsConfigRead", true)]
    [InlineData("PolicyGuardScopeRead", true)]
    // Also the reply of a released route.
    [InlineData("GroupRead", false)]
    [InlineData("UserRead", false)]
    public void WhatOnlyEarlyAccessOperationsUseIsMarked(string name, bool isEarlyAccess) =>
        AssertSource(
            name,
            "Early access: the API may change, and this type with it, also in a minor release.",
            isEarlyAccess
        );

    [Fact]
    public void TheTextOfTheSpecIsEscaped()
    {
        Property("UserRead", "key")["description"] =
            "a <b> & `c<d>` \"e\" </summary> {f}\n\nnext `g`,";
        AssertSource(
            "UserRead",
            "<summary>A &lt;b&gt; &amp; <c>c&lt;d&gt;</c> \"e\" &lt;/summary&gt; {f}.</summary> "
                + "<remarks>Next <c>g</c>.</remarks>"
        );
    }

    [Fact]
    public void TheSpellingIsCorrectedUntilTheSpecDoes()
    {
        AssertSource("TenantRead", "Arbitrary tenant attributes");
        files.Models["spelling"]!["corrected upstream"] = "";
        AssertProblem("a row for corrected upstream in spelling, which no model uses");
    }

    [Theory]
    [InlineData("""{"anyOf": [{"type": "integer"}, {"type": "string"}]}""", "several forms")]
    [InlineData("""{"type": "number"}""", "a type that the generator does not know: number")]
    [InlineData("""{"type": ["string", "null"]}""", "a type that the generator does not know: [")]
    [InlineData("""{"const": "a"}""", "a form that the generator does not know")]
    [InlineData("""{"oneOf": [{"type": "string"}]}""", "a form that the generator does not know")]
    [InlineData(
        """{"allOf": [{"$ref": "#/components/schemas/UserRole"}]}""",
        "a form that the generator does not know"
    )]
    [InlineData("""{"type": "string", "enum": ["a"]}""", "its own list of values")]
    [InlineData("""{"type": "integer", "default": [1]}""", "a default that the generator")]
    public void AFormThatTheGeneratorDoesNotKnowIsAProblem(string definition, string problem)
    {
        Plant("UserRead", "key", definition);
        AssertProblem($"UserRead.key has {problem}");
    }

    [Fact]
    public void TheFormsOfATextOrAListAreChecked()
    {
        Plant(
            "JwksConfig",
            "audience",
            """{"anyOf": [{"type": "string"}, {"type": "array", "items": {"type": "integer"}}]}"""
        );
        AssertProblem("JwksConfig.audience has several forms");
    }

    [Theory]
    [InlineData(Text)]
    [InlineData(List)]
    [InlineData(Texts)]
    [InlineData("""{"anyOf": [{"type": "object"}, {"type": "object"}]}""")]
    [InlineData("""{"type": "object", "oneOf": []}""")]
    [InlineData("""{"type": "object", "allOf": []}""")]
    [InlineData("""{"type": "object", "anyOf": []}""")]
    [InlineData("""{"type": "object", "patternProperties": {}}""")]
    public void ASchemaThatIsNoObjectWithFieldsIsAProblem(string definition)
    {
        Schemas.All(spec)["UserRole"] = JsonNode.Parse(definition);
        AssertProblem("UserRole is not an object with fixed fields");
        Schemas.All(spec)["UserCreateBulkOperationResult"] = JsonNode.Parse(definition);
        AssertProblem("UserCreateBulkOperationResult is not an object with fixed fields");
    }

    [Theory]
    [InlineData(
        """{"type": "array", "items": {"anyOf": [{"type": "string"}, {"type": "null"}]}}""",
        "holds values that can be null"
    )]
    [InlineData(
        """{"type": "object", "patternProperties": {"^a": {"type": "string"}, "^b": {}}}""",
        "is a map with several kinds of keys"
    )]
    public void AListOrMapThatTheSdkCannotReadIsAProblem(string definition, string problem)
    {
        Plant("UserRead", "parts", definition);
        AssertProblem($"UserRead.parts {problem}");
    }

    [Theory]
    [InlineData("""{"type": "string", "format": "date-time"}""", "is a time in a request")]
    [InlineData("{}", "can be anything, also in a request")]
    public void ARequestThatTheSdkCannotWriteIsAProblem(string definition, string problem)
    {
        Plant("UserCreate", "extra", definition);
        AssertProblem($"UserCreate.extra {problem}");
    }

    [Fact]
    public void ADecisionAboutTheTypeOfAFieldStopsWhenTheFieldChanges()
    {
        Plant("AuditLogObjectsModel", "project_object", Text);
        AssertProblem("AuditLogObjectsModel.project_object is not an object any more");
    }

    [Fact]
    public void ARequestCannotLeaveOutWhatTheApiRequires()
    {
        Property("UserCreate", "email")["hidden_from_schema"] = true;
        Schema("UserCreate")["required"]!.AsArray().Add("email");
        AssertProblem("UserCreate requires [email], which the model does not have");
    }

    [Fact]
    public void ARequiredFieldMustBeThereAndADefaultStandsForAMissingOne()
    {
        AssertSource("UserCreate", "public required string Key { get; init; }");
        AssertSource("UserRead", "Key = fields.Required(\"key\", JsonInput.Text),");
        Plant("UserRead", "added", """{"type": "string", "default": "a \"b\" é"}""");
        AssertSource("UserRead", """public string Added { get; init; } = "a \"b\" \u00e9";""");
        AssertSource(
            "UserRead",
            """Added = fields.Optional("added", JsonInput.Text) ?? "a \"b\" \u00e9","""
        );
    }

    [Fact]
    public void NoGeneratedLineIsLongerThan100Characters() =>
        Assert.All(
            Generate()
                .Where(file => file.Key.EndsWith(".cs", StringComparison.Ordinal))
                // A route has the whole path in one line, so that a search finds it.
                .Where(file => file.Key != RouteWriter.File),
            file =>
                Assert.All(file.Value.Split('\n'), line => Assert.True(line.Length <= 100, line))
        );

    [Fact]
    public void TheGeneratedFilesAreComparedWithTheCommittedOnes()
    {
        const string First = ModelGenerator.Models + "A.g.cs";
        const string Second = ModelGenerator.Models + "B.g.cs";
        const string Old = ModelGenerator.Models + "Old.g.cs";
        const string Handwritten = ModelGenerator.Models + "Handwritten.cs";
        var repository = Directory.CreateTempSubdirectory("models-").FullName;
        try
        {
            string PathOf(string file) => Path.Combine(repository, file);
            var generated = new Dictionary<string, string> { [First] = "a", [Second] = "b" };
            ModelGenerator.Write(repository, generated);
            Assert.Empty(ModelGenerator.Compare(repository, generated));

            File.WriteAllText(PathOf(First), "changed");
            File.Delete(PathOf(Second));
            File.WriteAllText(PathOf(Old), "");
            File.WriteAllText(PathOf(Handwritten), "");
            Assert.Equal(
                [
                    $"{Old} is not generated any more.",
                    $"{First} differs from what the generator writes.",
                    $"{Second} is missing.",
                ],
                ModelGenerator.Compare(repository, generated)
            );

            ModelGenerator.Write(repository, generated);
            Assert.Empty(ModelGenerator.Compare(repository, generated));
            Assert.True(File.Exists(PathOf(Handwritten)));
            Assert.False(File.Exists(PathOf(Old)));
        }
        finally
        {
            Directory.Delete(repository, recursive: true);
        }
    }

    private static JsonObject LoadSpec()
    {
        var problems = new List<string>();
        var specs = PinnedSpecs.Load(Committed, problems);
        var corrections = JsonText.Read(Path.Combine(Committed, "corrections.json"));
        problems.AddRange(Corrections.Apply(corrections, specs));
        Assert.Empty(problems);
        return specs[PinnedSpecs.ControlPlane];
    }

    private SortedDictionary<string, string> Generate()
    {
        var problems = new List<string>();
        var generated = ModelGenerator.Generate(spec, files, problems);
        Assert.Empty(problems);
        return generated;
    }

    private void AssertProblem(string expected)
    {
        var problems = new List<string>();
        Assert.Empty(ModelGenerator.Generate(spec, files, problems));
        Assert.Contains(problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    /// <summary>Looks for a text in a generated type, without its line breaks.</summary>
    private void AssertSource(string name, string expected, bool isThere = true)
    {
        var source = Generate()[$"{ModelGenerator.Models}{name}.g.cs"];
        var line = LineBreaks().Replace(source, " ");
        line = line.Replace("<para>", "").Replace("</para>", "").Replace("> ", ">");
        expected = expected.Replace("> ", ">");
        Assert.True(line.Contains(expected, StringComparison.Ordinal) == isThere, source);
    }

    private JsonObject Schema(string name) => Schemas.All(spec)[name]!.AsObject();

    private JsonObject Property(string schema, string field) =>
        Schema(schema)["properties"]![field]!.AsObject();

    private void Plant(string schema, string field, string definition) =>
        Schema(schema)["properties"]![field] = JsonNode.Parse(definition);

    private JsonObject ModelRow(string schema) => Row("models", "schema", schema);

    private JsonObject FieldRow(string field) => Row("fields", "field", field);

    private JsonObject Row(string list, string key, string value) =>
        JsonText.Objects(files.Models, list).Single(row => JsonText.Member(row, key) == value);

    /// <summary>A line break with the indentation and the comment marks after it.</summary>
    [GeneratedRegex(@"\s*\n\s*(/// *)?")]
    private static partial Regex LineBreaks();
}
