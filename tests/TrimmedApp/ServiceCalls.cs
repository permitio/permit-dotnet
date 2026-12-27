using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

/// <summary>A call, the request that it must send, and a value that it must return.</summary>
internal sealed record ServiceCall(
    string Request,
    string Body,
    string Reply,
    Func<Permit, Task<object?>> SendAsync,
    object? Value
)
{
    public int Status { get; init; } = 200;
}

/// <summary>
/// One call of each service, against a local server. <c>TrimmedApp</c> makes them as a trimmed and
/// as a native application, and <c>TrimmedAppTests</c> in an ordinary runtime.
/// </summary>
internal static class ServiceCalls
{
    // The values in model-samples.json.
    private const string Text = "text";
    private const string Hidden = "a secret";
    private const long Number = 9007199254740993;
    private static readonly DateTimeOffset Time = new(2026, 12, 22, 18, 33, 40, 123, 456, default);

    private static readonly Dictionary<string, object?> Level = new() { ["level"] = 2 };

    /// <summary>Questions to the PDP, with a value of each kind, and an error of the API.</summary>
    private static ServiceCall[] OfClient =>
        [
            new(
                "POST /allowed",
                """{"user":{"key":"ann"},"action":"read","resource":"""
                    + """{"type":"document","tenant":"default","context":{"tenant":"default"}}"""
                    + ""","context":{"text":"é","yes":true"""
                    + ""","id":"00000000-0000-0000-0000-000000000000","int":1"""
                    + ""","time":"2026-12-22T18:33:40.123456+00:00","long":9007199254740993"""
                    + ""","decimal":1.10,"double":0.5,"numbers":[1,2],"map":{"a":1}"""
                    + ""","node":{"a":null},"none":null}}""",
                """{"allow":true}""",
                permit =>
                    Read(
                        permit.CheckAsync(
                            "ann",
                            "read",
                            "document",
                            new Dictionary<string, object?>
                            {
                                ["text"] = "é",
                                ["yes"] = true,
                                ["id"] = Guid.Empty,
                                ["int"] = 1,
                                ["time"] = Time,
                                ["long"] = Number,
                                ["decimal"] = 1.10m,
                                ["double"] = 0.5,
                                ["numbers"] = new List<int> { 1, 2 },
                                ["map"] = new Dictionary<string, int> { ["a"] = 1 },
                                ["node"] = new JsonObject { ["a"] = null },
                                ["none"] = null,
                            }
                        ),
                        allowed => allowed
                    ),
                true
            ),
            new(
                "POST /allowed/bulk",
                """[{"user":{"key":"ann"},"action":"read","resource":"""
                    + """{"type":"document","tenant":"a","context":{"tenant":"a"}}},"""
                    + """{"user":{"key":"ann"},"action":"read","resource":"""
                    + """{"type":"document","tenant":"b","context":{"tenant":"b"}}}]""",
                """{"allow":[{"allow":false},{"allow":true}]}""",
                permit =>
                    Read(
                        permit.FilterObjectsAsync(
                            "ann",
                            "read",
                            [(Id: 7, Tenant: "a"), (Id: 8, Tenant: "b")],
                            report => new Resource("document") { Tenant = report.Tenant }
                        ),
                        reports => reports.Single().Id
                    ),
                8
            ),
            new(
                "GET /v2/schema/p/e/roles/none",
                "",
                """{"id":"1","title":"none","error_code":"NOT_FOUND","message":"why"}""",
                async permit =>
                {
                    try
                    {
                        return await permit.Roles.GetAsync("none");
                    }
                    catch (PermitNotFoundException e)
                    {
                        return $"{e.Operation} {e.Code}";
                    }
                },
                "Roles.GetAsync NOT_FOUND"
            )
            {
                Status = 404,
            },
        ];

    /// <summary>Makes all calls, and returns the differences.</summary>
    /// <param name="samples">The content of model-samples.json.</param>
    public static async Task<IReadOnlyList<string>> FindProblemsAsync(string samples)
    {
        var replies = JsonNode
            .Parse(samples)!
            .AsArray()
            .ToDictionary(
                sample => sample!["class"]!.GetValue<string>(),
                sample => sample!["json"]!.ToJsonString()
            );
        var calls = OfClient.Concat(OfServices(model => replies[model])).ToList();
        using var server = new RawServer([
            .. calls.Select(call => RawServer.Status(call.Status, call.Reply)),
        ]);
        using var log = new ServiceLog();
        using var permit = new Permit(
            new PermitClientOptions
            {
                ApiKey = "synthetic",
                ApiUrl = server.Url,
                PdpUrl = server.Url,
                Project = "p",
                Environment = "e",
            },
            log
        );
        var problems = new List<string>();
        foreach (var call in calls)
        {
            var before = server.Requests.Count;
            var value = await call.SendAsync(permit);
            var sent = server.Requests.Skip(before).Select(sent => $"{sent.Line} {sent.Body}");
            Compare($"{call.Request} HTTP/1.1 {call.Body}", string.Join('\n', sent));
            Compare($"{call.Request} returns {call.Value}", $"{call.Request} returns {value}");
        }
        // The client reads the interfaces of a collection, and the trimmer must keep them.
        object[] withKeys = [new HttpRequestMessage().Headers, "".ToLookup(letter => letter)];
        foreach (var value in withKeys)
        {
            var context = new Dictionary<string, object?> { ["value"] = value };
            try
            {
                await permit.CheckAsync("ann", "read", "document", context);
                problems.Add($"{value.GetType()} was sent.");
            }
            catch (ArgumentException) { }
        }
        var uncalled = typeof(Permit)
            .GetProperties()
            .Where(property => property.PropertyType.Name == $"{property.Name}Service")
            .Select(property => property.Name)
            .Except(log.Services);
        problems.AddRange(
            uncalled.Select(service =>
                $"Call permit.{service} in tests/TrimmedApp/ServiceCalls.cs."
            )
        );
        return problems;

        void Compare(string expected, string actual)
        {
            if (expected != actual)
            {
                problems.Add($"Expected: {expected}\n  Actual: {actual}");
            }
        }
    }

    /// <summary>Returns a call of each service, in the order of their names.</summary>
    /// <param name="sampleOf">Returns the JSON of a model with a value in each field.</param>
    private static ServiceCall[] OfServices(Func<string, string> sampleOf) =>
        [
            new(
                "POST /v2/facts/p/e/access_requests/requests/user/ann/tenant/acme",
                """{"access_request_details":{"role":"editor","tenant":"acme"}}""",
                sampleOf("AccessRequestRead"),
                permit =>
                    Read(
                        permit.AccessRequests.CreateAsync(
                            "requests",
                            "ann",
                            "acme",
                            new()
                            {
                                Details = new() { Role = "editor", Tenant = "acme" },
                            }
                        ),
                        request => request.Details.Role
                    ),
                Text
            ),
            new(
                "POST /v2/api-key",
                """{"object_type":"env","organization_id":"o"}""",
                sampleOf("ApiKeyRead"),
                permit =>
                    Read(
                        permit.ApiKeys.CreateAsync(
                            new() { OrganizationId = "o", ObjectType = ApiKeyObjectType.Env }
                        ),
                        key => key.Secret?.Reveal()
                    ),
                Hidden
            ),
            new(
                "GET /v2/pdps/p/e/audit_logs?tenant=acme&page=1",
                "",
                $$"""{"data":[{{sampleOf("AuditLogRead")}}],"total_count":1}""",
                permit =>
                    Read(permit.AuditLogs.ListAsync(new() { Tenant = "acme" }), page =>
                        page.Items.Single().Input?.GetProperty("n").GetInt64()
                    ),
                Number
            ),
            new(
                "POST /access/v1/evaluation",
                """{"subject":{"type":"user","id":"ann"},"action":{"name":"read"},"resource":"""
                    + """{"type":"document","id":"r-7"},"context":{"level":2}}""",
                """{"decision":true,"context":{"reason":"role"}}""",
                permit =>
                    Read(
                        permit.AuthZen.EvaluateAsync(
                            new(new("user", "ann"), "read", new("document") { Id = "r-7" })
                            {
                                Context = Level,
                            }
                        ),
                        answer => $"{answer.Decision} {answer.Context["reason"]}"
                    ),
                "True role"
            ),
            new(
                "POST /v2/facts/p/e/set_rules",
                """{"permission":"document:read","resource_set":"drafts","user_set":"staff"}""",
                $"[{sampleOf("ConditionSetRuleRead")}]",
                permit =>
                    Read(
                        permit.ConditionSetRules.CreateAsync(
                            new()
                            {
                                UserSet = "staff",
                                Permission = "document:read",
                                ResourceSet = "drafts",
                            }
                        ),
                        rules => rules.Single().UpdatedAt
                    ),
                Time
            ),
            new(
                "POST /v2/schema/p/e/condition_sets",
                """{"conditions":{"user.level":{"equals":2}}"""
                    + ""","key":"staff","name":"Staff","type":"userset"}""",
                sampleOf("ConditionSetRead"),
                permit =>
                    Read(
                        permit.ConditionSets.CreateAsync(
                            new()
                            {
                                Key = "staff",
                                Name = "Staff",
                                Type = ConditionSetType.Userset,
                                Conditions = new Dictionary<string, object?>
                                {
                                    ["user.level"] = new Dictionary<string, object?>
                                    {
                                        ["equals"] = 2,
                                    },
                                },
                            }
                        ),
                        set => set.Conditions["n"].GetInt64()
                    ),
                Number
            ),
            new(
                "POST /v2/auth/elements_login_as",
                """{"tenant_id":"acme","user_id":"ann"}""",
                sampleOf("ElementsLogin"),
                permit =>
                    Read(permit.Elements.LoginAsUserAsync("ann", "acme"), login =>
                        login.Token?.Reveal()
                    ),
                Hidden
            ),
            new(
                "POST /v2/elements/p/e/config",
                """{"elements_type":"audit_log","key":"logs","name":"Logs","roles_to_levels":"""
                    + """{"LEVEL_1":["admin"]},"settings":{"level":2}}""",
                sampleOf("ElementsConfigRead"),
                permit =>
                    Read(
                        permit.ElementsConfigs.CreateAsync(
                            new()
                            {
                                Key = "logs",
                                Name = "Logs",
                                ElementsType = ElementsType.AuditLog,
                                RolesToLevels = new Dictionary<string, IReadOnlyList<string>>
                                {
                                    ["LEVEL_1"] = ["admin"],
                                },
                                Settings = Level,
                            }
                        ),
                        config => config.RolesToLevels.Values.Single().Single().Name
                    ),
                Text
            ),
            new(
                "POST /v2/projects/main/envs",
                """{"key":"staging","name":"Staging"}""",
                sampleOf("EnvironmentRead"),
                permit =>
                    Read(
                        permit.Environments.CreateAsync(
                            "main",
                            new() { Key = "staging", Name = "Staging" }
                        ),
                        environment => environment.Jwks?.Ttl
                    ),
                Number
            ),
            new(
                "POST /v2/schema/p/e/groups",
                """{"group_instance_key":"support","group_tenant":"acme"}""",
                sampleOf("GroupWithMembers"),
                permit =>
                    Read(
                        permit.Groups.CreateAsync(
                            new() { GroupInstanceKey = "support", GroupTenant = "acme" }
                        ),
                        group => group.Users?.Single()
                    ),
                Text
            ),
            new(
                "POST /v2/pdps/p/e/configs/refresh",
                """{"reason":"why"}""",
                sampleOf("PdpDataRefreshResponse"),
                permit =>
                    Read(permit.Pdps.RefreshAllAsync(new() { Reason = "why" }), refresh =>
                        refresh.PdpIds.Single()
                    ),
                Text
            ),
            new(
                "POST /v2/policy_guards/scopes",
                """{"key":"rules","policy_guard_scope_details":[{"project_id":"main"}]}""",
                sampleOf("PolicyGuardScopeRead"),
                permit =>
                    Read(
                        permit.PolicyGuards.CreateScopeAsync(
                            new()
                            {
                                Key = "rules",
                                PolicyGuardScopeDetails = [new() { ProjectId = "main" }],
                            }
                        ),
                        scope => scope.PolicyGuardScopeDetails?.Single().ProjectId
                    ),
                Text
            ),
            new(
                "POST /v2/projects",
                """{"key":"main","name":"Main","settings":{"level":2}}""",
                sampleOf("ProjectRead"),
                permit =>
                    Read(
                        permit.Projects.CreateAsync(
                            new()
                            {
                                Key = "main",
                                Name = "Main",
                                Settings = Level,
                            }
                        ),
                        project => project.CreatedAt
                    ),
                Time
            ),
            new(
                "POST /v2/facts/p/e/proxy_configs",
                """{"auth_mechanism":"Bearer","key":"stripe","name":"Stripe","secret":"key"}""",
                sampleOf("ProxyConfigRead"),
                permit =>
                    Read(
                        permit.ProxyConfigs.CreateAsync(
                            new()
                            {
                                Key = "stripe",
                                Name = "Stripe",
                                Secret = ProxyConfigSecret.Bearer("key"),
                            }
                        ),
                        config => config.MappingRules.Single().Headers?["a_key"]
                    ),
                Hidden
            ),
            new(
                "POST /v2/facts/p/e/relationship_tuples",
                """{"object":"document:report-7","relation":"parent","subject":"folder:finance"}""",
                sampleOf("RelationshipTupleRead"),
                permit =>
                    Read(
                        permit.RelationshipTuples.CreateAsync(
                            new()
                            {
                                Subject = "folder:finance",
                                Relation = "parent",
                                ObjectKey = "document:report-7",
                            }
                        ),
                        tuple => tuple.ObjectKey
                    ),
                Text
            ),
            new(
                "POST /v2/schema/p/e/resources/document/action_groups",
                """{"key":"view","name":"View"}""",
                sampleOf("ResourceActionGroupRead"),
                permit =>
                    Read(
                        permit.ResourceActionGroups.CreateAsync(
                            "document",
                            new() { Key = "view", Name = "View" }
                        ),
                        group => group.Actions.Single()
                    ),
                Text
            ),
            new(
                "POST /v2/schema/p/e/resources/document/actions",
                """{"key":"read","name":"Read"}""",
                sampleOf("ResourceActionRead"),
                permit =>
                    Read(
                        permit.ResourceActions.CreateAsync(
                            "document",
                            new() { Key = "read", Name = "Read" }
                        ),
                        action => action.Key
                    ),
                Text
            ),
            new(
                "POST /v2/schema/p/e/resources/document/attributes",
                """{"key":"level","type":"number"}""",
                sampleOf("ResourceAttributeRead"),
                permit =>
                    Read(
                        permit.ResourceAttributes.CreateAsync(
                            "document",
                            new() { Key = "level", Type = AttributeType.Number }
                        ),
                        attribute => attribute.Type
                    ),
                AttributeType.Bool
            ),
            new(
                "POST /v2/facts/p/e/resource_instances",
                """{"attributes":{"level":2},"key":"r-7","resource":"document","tenant":"acme"}""",
                sampleOf("ResourceInstanceRead"),
                permit =>
                    Read(
                        permit.ResourceInstances.CreateAsync(
                            new()
                            {
                                Key = "r-7",
                                Resource = "document",
                                Tenant = "acme",
                                Attributes = Level,
                            }
                        ),
                        instance => instance.Attributes?["n"].GetInt64()
                    ),
                Number
            ),
            new(
                "POST /v2/schema/p/e/resources/document/relations",
                """{"key":"parent","name":"Parent","subject_resource":"folder"}""",
                sampleOf("RelationRead"),
                permit =>
                    Read(
                        permit.ResourceRelations.CreateAsync(
                            "document",
                            new()
                            {
                                Key = "parent",
                                Name = "Parent",
                                SubjectResource = "folder",
                            }
                        ),
                        relation => relation.SubjectResource
                    ),
                Text
            ),
            new(
                "POST /v2/schema/p/e/resources/document/roles",
                """{"key":"editor","name":"Editor"}""",
                sampleOf("ResourceRoleRead"),
                permit =>
                    Read(
                        permit.ResourceRoles.CreateAsync(
                            "document",
                            new() { Key = "editor", Name = "Editor" }
                        ),
                        role => role.Permissions?.Single()
                    ),
                Text
            ),
            new(
                "POST /v2/schema/p/e/resources",
                """{"actions":{"read":{"name":"Read"}},"key":"document","name":"Document"}""",
                sampleOf("ResourceRead"),
                permit =>
                    Read(
                        permit.Resources.CreateAsync(
                            new()
                            {
                                Key = "document",
                                Name = "Document",
                                Actions = new Dictionary<string, ActionBlockEditable>
                                {
                                    ["read"] = new() { Name = "Read" },
                                },
                            }
                        ),
                        resource => resource.Actions?.Values.Single().Name
                    ),
                Text
            ),
            new(
                "POST /v2/facts/p/e/role_assignments",
                """{"role":"editor","tenant":"acme","user":"ann"}""",
                sampleOf("RoleAssignmentRead"),
                permit =>
                    Read(
                        permit.RoleAssignments.AssignAsync(
                            new()
                            {
                                User = "ann",
                                Role = "editor",
                                Tenant = "acme",
                            }
                        ),
                        assignment => assignment.CreatedAt
                    ),
                Time
            ),
            new(
                "POST /v2/schema/p/e/roles",
                """{"key":"editor","name":"Editor"}""",
                sampleOf("RoleRead"),
                permit =>
                    Read(
                        permit.Roles.CreateAsync(new() { Key = "editor", Name = "Editor" }),
                        role => role.Key
                    ),
                Text
            ),
            new(
                "POST /v2/facts/p/e/tenants",
                """{"key":"acme","name":"Acme"}""",
                sampleOf("TenantRead"),
                permit =>
                    Read(
                        permit.Tenants.CreateAsync(new() { Key = "acme", Name = "Acme" }),
                        tenant => tenant.Name
                    ),
                Text
            ),
            new(
                "POST /v2/schema/p/e/users/attributes",
                """{"key":"level","type":"number"}""",
                sampleOf("ResourceAttributeRead"),
                permit =>
                    Read(
                        permit.UserAttributes.CreateAsync(
                            new() { Key = "level", Type = AttributeType.Number }
                        ),
                        attribute => attribute.BuiltIn
                    ),
                true
            ),
            new(
                "POST /v2/facts/p/e/user_invites/invite/approve",
                """{"attributes":null,"email":"ann@example.com","key":"ann"}""",
                sampleOf("UserRead"),
                permit =>
                    Read(
                        permit.UserInvites.ApproveAsync(
                            "invite",
                            new()
                            {
                                Key = "ann",
                                Email = "ann@example.com",
                                Attributes = null,
                            }
                        ),
                        user => user.Email
                    ),
                Hidden
            ),
            new(
                "POST /v2/facts/p/e/users",
                """{"attributes":{"level":2},"key":"ann"}""",
                sampleOf("UserRead"),
                permit =>
                    Read(
                        permit.Users.CreateAsync(new() { Key = "ann", Attributes = Level }),
                        user => user.Roles?.Single().Tenant
                    ),
                Text
            ),
        ];

    private static async Task<object?> Read<T>(Task<T> call, Func<T, object?> value) =>
        value(await call);

    /// <summary>Keeps the services that the client names in its log.</summary>
    private sealed class ServiceLog : ILoggerFactory, ILogger
    {
        public HashSet<string> Services { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;

        public void AddProvider(ILoggerProvider provider) { }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        ) => Services.Add(formatter(state, exception).Split('.')[0]);

        public void Dispose() { }
    }
}
