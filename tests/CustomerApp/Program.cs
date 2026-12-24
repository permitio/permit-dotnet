// The code of a customer, which also calls each method in the folder Calls. After the release of
// 2.0.0, a change that this code needs in order to compile again is a breaking change. Add new
// types and calls, and don't change the existing lines.
using PermitSDK;
using PermitSDK.Api;

var options = new PermitClientOptions
{
    ApiKey = "synthetic",
    ApiUrl = new Uri("https://api.example.com"),
    PdpUrl = new Uri("http://localhost:7766"),
    Timeout = TimeSpan.FromSeconds(10),
    ApiTimeout = TimeSpan.FromSeconds(20),
    PdpTimeout = TimeSpan.FromSeconds(2),
    MaxRetries = 2,
    Project = "main",
    Environment = "production",
    DefaultTenant = "main",
    Context = new Dictionary<string, object?> { ["region"] = "eu" },
    ConfigureHandler = handler => handler.MaxConnectionsPerServer = 50,
};
using var permit = new Permit(options);
Console.WriteLine($"{permit.GetType()} on .NET {Environment.Version}");
Console.WriteLine($"{ApiModels.Create().Length} types of the API");

Environment.SetEnvironmentVariable("PERMIT_API_KEY", "synthetic");
using var fromEnvironment = Permit.FromEnvironment();
using var staging = permit.WithScope("main", "staging");
using var hasty = permit.WithTimeout(TimeSpan.FromSeconds(1));
Console.WriteLine(await staging.GetScopeAsync());

// What a test double returns or throws.
var scope = new Scope { Project = "main", Environment = "production" };
var list = new ListOptions { Page = 1, PerPage = 50 };
var page = new Page<string>
{
    Items = ["report"],
    Number = list.Page,
    TotalCount = 1,
};
Console.WriteLine($"{scope}, {list}, {page}");
Console.WriteLine($"{await Decisions.CountAsync()} decisions of a test double");
Console.WriteLine(await AuthZen.AskAsync());

var userSets = new ConditionSetListOptions { Type = ConditionSetType.Userset, Search = "staff" };
Console.WriteLine($"{permit.ConditionSets.ListAllAsync(userSets) is not null}: {userSets}");
var rules = new ConditionSetRuleListOptions
{
    UserSet = "staff",
    Permission = "read",
    ResourceSet = "drafts",
};
Console.WriteLine($"{permit.ConditionSetRules.ListAllAsync(rules) is not null}: {rules}");
var roles = new RoleListOptions
{
    Search = "edit",
    Attributes = new Dictionary<string, object?> { ["level"] = 2 },
    IncludeTotalCount = true,
};
Console.WriteLine($"{permit.Roles.ListAllAsync(roles) is not null}: {roles}");
Console.WriteLine(permit.ResourceRoles.ListAllAsync("document") is not null);

var viaPdp = new PermitClientOptions
{
    ApiKey = "synthetic",
    FactsViaPdp = true,
    WaitForSync = TimeSpan.FromSeconds(5),
    SyncPolicy = SyncPolicy.Ignore,
};
using var writer = new Permit(viaPdp);
var users = writer.Users.WithWaitForSync(TimeSpan.FromSeconds(10), SyncPolicy.Fail);
Console.WriteLine(users.GetType());

var teams = new GroupListOptions
{
    Tenant = "acme",
    Resource = "team",
    Search = "sup",
};
Console.WriteLine($"{permit.Groups.ListAllAsync(teams) is not null}: {teams}");

var billing = new Dictionary<string, object?> { ["owner"] = "billing", ["level"] = 3 };
var resources = new ResourceListOptions
{
    Search = "document",
    TypeAttributes = billing,
    IncludeBuiltIn = true,
    IncludeTotalCount = true,
};
var actions = new ResourceActionListOptions { Attributes = billing };
var actionGroups = new ResourceActionGroupListOptions { Attributes = billing };
Console.WriteLine($"{resources}, {actions}, {actionGroups}");

var asked = new AccessRequestListOptions
{
    Status = RequestStatus.Pending,
    Role = "editor",
    Resource = "document",
    ResourceInstance = "report-7",
};
var requests = permit.AccessRequests.ListAllAsync("requests", "ada", "acme", asked);
Console.WriteLine($"{requests is not null}: {asked}");
var token = new Secret("synthetic");
var askedByAll = new ElementsAccessRequestListOptions { Tenant = "acme", Role = "editor" };
var seen = permit.Elements.ListAllAccessRequestsAsync("requests", token, askedByAll);
Console.WriteLine($"{seen is not null}: {askedByAll}");
var open = new OperationApprovalListOptions { Status = RequestStatus.Pending };
var approvals = permit.Elements.ListAllOperationApprovalsAsync("approvals", token, open);
Console.WriteLine($"{approvals is not null}: {open}");

var instances = new ResourceInstanceListOptions
{
    Tenant = "acme",
    Resource = "document",
    Search = ["report-7", "report-8"],
    IncludeTotalCount = true,
};
var tuples = new RelationshipTupleListOptions
{
    Tenant = "acme",
    Subject = "folder:finance",
    Relation = "parent",
    ObjectKey = "document:report-7",
    SubjectType = "folder",
    ObjectType = "document",
    IncludeTotalCount = true,
};
Console.WriteLine($"{instances}, {tuples}");

var admins = new UserListOptions { Role = "admin", SearchOperator = SearchOperator.Startswith };
Console.WriteLine($"{permit.Users.ListAllAsync(admins) is not null}: {admins}");
var assigned = new RoleAssignmentListOptions { Users = ["ann"], Tenants = ["acme"] };
Console.WriteLine($"{permit.RoleAssignments.ListAllAsync(assigned) is not null}: {assigned}");
Console.WriteLine(new UserSyncResult { User = new UserRead(), Created = true });

var tenants = new TenantListOptions
{
    Search = "acme",
    Attributes = new Dictionary<string, object?> { ["tier"] = "gold" },
    IncludeTotalCount = true,
};
Console.WriteLine($"{permit.Tenants.ListAllAsync(tenants) is not null}: {tenants}");
var members = new TenantUserListOptions
{
    Search = "ann",
    Role = "admin",
    IncludeResourceInstanceRoles = true,
};
Console.WriteLine(
    $"{permit.Tenants.ListAllTenantUsersAsync("acme", members) is not null}: {members}"
);
Console.WriteLine(writer.Tenants.WithWaitForSync(TimeSpan.FromSeconds(10)).GetType());
Console.WriteLine(permit.UserAttributes.ListAllAsync(list) is not null);
var invites = new UserInviteListOptions
{
    Search = "ann",
    Role = "admin",
    Tenant = "acme",
};
Console.WriteLine($"{permit.UserInvites.ListAllAsync(invites) is not null}: {invites}");

var keysOfProject = new ApiKeyListOptions
{
    ObjectType = ApiKeyObjectType.Env,
    ProjectId = "5f2d",
    PerPage = 50,
};
Console.WriteLine($"{permit.ApiKeys.ListAllAsync(keysOfProject) is not null}: {keysOfProject}");

var denied = new AuditLogListOptions
{
    QueryType = AuditLogQueryType.Check,
    Decision = false,
    Action = "read",
    PdpId = "5f2d",
    Tenant = "acme",
    From = DateTimeOffset.UtcNow.AddHours(-1),
    To = DateTimeOffset.UtcNow,
    Resources = ["document"],
    Users = ["ann@example.com"],
};
Console.WriteLine($"{permit.AuditLogs.ListAllAsync(denied) is not null}: {denied}");

var credentials = new Dictionary<string, string> { ["x-api-key"] = "synthetic" };
ProxyConfigSecret[] proxySecrets =
[
    ProxyConfigSecret.Bearer("synthetic"),
    ProxyConfigSecret.Basic("ann", "synthetic"),
    ProxyConfigSecret.Headers(credentials),
];
Console.WriteLine($"{proxySecrets[0]}, {proxySecrets[2].RevealHeaders()?.Count}");

const string Operation = "Users.GetAsync";
PermitException[] errors =
[
    new PermitApiException(Operation, 400)
    {
        Code = "INVALID",
        Detail = "why",
        RequestId = "1",
    },
    new PermitUnauthorizedException(Operation),
    new PermitForbiddenException(Operation),
    new PermitNotFoundException(Operation),
    new PermitConflictException(Operation),
    new PermitValidationException(Operation)
    {
        Errors = [new PermitFieldError("body.key", "is missing") { Type = "missing" }],
    },
    new PermitRateLimitedException(Operation) { RetryAfter = TimeSpan.FromSeconds(1) },
    new PermitServerException(Operation),
    new PermitConnectionException(Operation, "no reply"),
    new PermitTimeoutException(Operation, "too late"),
    new PermitUnexpectedResponseException(Operation, "no decision", 200) { RequestId = "1" },
];
foreach (var error in errors)
{
    Console.WriteLine(error.Message);
}

var notCalled = SdkMethods.NotCalledBy(typeof(SdkMethods).Assembly).ToList();
foreach (var method in notCalled)
{
    Console.Error.WriteLine($"Call {SdkMethods.TextOf(method)} in tests/CustomerApp/Calls.");
}
return notCalled.Count == 0 ? 0 : 1;
