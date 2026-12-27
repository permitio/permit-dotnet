// The code of a customer that creates each type of the API with what it needs. After the release
// of 2.0.0, a change that these lines need in order to compile again is a breaking change. Add new
// types here, and don't change the existing lines.
using PermitSDK.Api;

internal static class ApiModels
{
    public static object[] Create() =>
        [
            new AccessRequestCreateDetails { Role = "a", Tenant = "a" },
            new AccessRequestDetails(),
            new AccessRequestListItem(),
            new AccessRequestRead(),
            new AccessRequestReview(),
            new AccessRequestReviewDeny(),
            new AccessRequestUserCreate
            {
                Details = new AccessRequestCreateDetails { Role = "a", Tenant = "a" },
            },
            new ActionBlockEditable(),
            new ActionBlockRead(),
            new ApiErrorCode("a"),
            new ApiKeyCreate { OrganizationId = "a" },
            new ApiKeyObjectType("a"),
            new ApiKeyOwnerType("a"),
            new ApiKeyRead(),
            new AttributeBlockEditable { Type = new AttributeType("a") },
            new AttributeBlockRead(),
            new AttributeType("a"),
            new AuditLogAction(),
            new AuditLogDetailedRead(),
            new AuditLogObjects(),
            new AuditLogQueryType("a"),
            new AuditLogRead(),
            new AuditLogResource(),
            new AuditLogResourceAttribute(),
            new AuditLogTenant(),
            new AuditLogUser(),
            new AuthMechanism("a"),
            new BulkRoleAssignmentReport(),
            new BulkRoleUnassignmentReport(),
            new ConditionSetCreate
            {
                Conditions = new Dictionary<string, object?>
                {
                    ["allOf"] = new[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["user.a"] = new Dictionary<string, object?> { ["equals"] = "a" },
                        },
                    },
                },
                Key = "a",
                Name = "a",
            },
            new ConditionSetRead(),
            new ConditionSetRenderIssueRead(),
            new ConditionSetRuleCreate
            {
                Permission = "a",
                ResourceSet = "a",
                UserSet = "a",
            },
            new ConditionSetRuleRead(),
            new ConditionSetRuleRemove
            {
                Permission = "a",
                ResourceSet = "a",
                UserSet = "a",
            },
            new ConditionSetType("a"),
            new ConditionSetUpdate(),
            new DerivedRoleBlockEdit(),
            new DerivedRoleBlockRead(),
            new DerivedRoleRuleCreate
            {
                LinkedByRelation = "a",
                OnResource = "a",
                Role = "a",
            },
            new DerivedRoleRuleDelete
            {
                LinkedByRelation = "a",
                OnResource = "a",
                Role = "a",
            },
            new DerivedRoleRuleRead(),
            new ElementsConfigCreate
            {
                ElementsType = new ElementsType("a"),
                Key = "a",
                Name = "a",
                RolesToLevels = new Dictionary<string, IReadOnlyList<string>>(),
                Settings = new Dictionary<string, object?>(),
            },
            new ElementsConfigRead(),
            new ElementsConfigUpdate
            {
                RolesToLevels = new Dictionary<string, IReadOnlyList<string>>(),
            },
            new ElementsLogin(),
            new ElementsType("a"),
            new EnvironmentCopy { TargetEnvironment = new EnvironmentCopyTarget() },
            new EnvironmentCopyConflictStrategy("a"),
            new EnvironmentCopyScope(),
            new EnvironmentCopyScopeFilters(),
            new EnvironmentCopyTarget(),
            new EnvironmentCreate { Key = "a", Name = "a" },
            new EnvironmentRead(),
            new EnvironmentStatistics(),
            new EnvironmentUpdate(),
            new EnvironmentWithStatistics(),
            new ErrorDetails(),
            new GroupAddRole
            {
                Resource = "a",
                ResourceInstance = "a",
                Role = "a",
                Tenant = "a",
            },
            new GroupAssignUser { Tenant = "a" },
            new GroupAssignment { GroupInstanceKey = "a" },
            new GroupCreate { GroupInstanceKey = "a", GroupTenant = "a" },
            new GroupRead(),
            new GroupRoleRead(),
            new GroupRoleResource(),
            new GroupUserRead(),
            new GroupWithMembers(),
            new Jwks { Keys = [] },
            new JwksConfig(),
            new MappingRule
            {
                HttpMethod = new MappingRuleHttpMethod("a"),
                Resource = "a",
                Url = "a",
            },
            new MappingRuleHttpMethod("a"),
            new MappingRuleUpdate
            {
                HttpMethod = new MappingRuleHttpMethod("a"),
                Resource = "a",
                Url = "a",
            },
            new MappingRuleUrlType("a"),
            new MemberAccessLevel("a"),
            new MissingUserPolicy("a"),
            new OperationApprovalCreateDetails { Resource = "a", Tenant = "a" },
            new OperationApprovalDetails(),
            new OperationApprovalListItem(),
            new OperationApprovalRead(),
            new OperationApprovalReview(),
            new OperationApprovalUserCreate
            {
                Details = new OperationApprovalCreateDetails { Resource = "a", Tenant = "a" },
            },
            new PdpConfigRead(),
            new PdpDataRefreshRequest(),
            new PdpDataRefreshResponse(),
            new PermissionLevelRoleRead(),
            new PolicyGuardConditionSet
            {
                Attribute = "a",
                Key = "a",
                Operator = "a",
                Value = "a",
            },
            new PolicyGuardRuleCreate
            {
                ActionKey = "a",
                IsAllowed = true,
                ResourceKey = "a",
            },
            new PolicyGuardRuleItem { ActionKey = "a", ResourceKey = "a" },
            new PolicyGuardRuleRead(),
            new PolicyGuardScopeAssociate { ProjectId = "a" },
            new PolicyGuardScopeCreate { Key = "a" },
            new PolicyGuardScopeDetail(),
            new PolicyGuardScopeDetailCreate { ProjectId = "a" },
            new PolicyGuardScopeRead(),
            new ProjectCreate { Key = "a", Name = "a" },
            new ProjectRead(),
            new ProjectUpdate(),
            new ProxyConfigCreate
            {
                Key = "a",
                Name = "a",
                Secret = null,
            },
            new ProxyConfigRead(),
            new ProxyConfigUpdate(),
            new RelationBlockRead(),
            new RelationCreate
            {
                Key = "a",
                Name = "a",
                SubjectResource = "a",
            },
            new RelationRead(),
            new RelationSummary(),
            new RelationshipTupleCreate
            {
                ObjectKey = "a",
                Relation = "a",
                Subject = "a",
            },
            new RelationshipTupleDelete
            {
                ObjectKey = "a",
                Relation = "a",
                Subject = "a",
            },
            new RelationshipTupleDetailedRead(),
            new RelationshipTupleRead(),
            new RelationshipTupleSummary(),
            new RenderIssueCode("a"),
            new RequestStatus("a"),
            new RequestType("a"),
            new ResourceActionCreate { Key = "a", Name = "a" },
            new ResourceActionGroupCreate { Key = "a", Name = "a" },
            new ResourceActionGroupRead(),
            new ResourceActionGroupUpdate(),
            new ResourceActionRead(),
            new ResourceActionUpdate(),
            new ResourceAttributeCreate { Key = "a", Type = new AttributeType("a") },
            new ResourceAttributeRead(),
            new ResourceAttributeUpdate(),
            new ResourceCreate
            {
                Actions = new Dictionary<string, ActionBlockEditable>(),
                Key = "a",
                Name = "a",
            },
            new ResourceInstanceCreate
            {
                Key = "a",
                Resource = "a",
                Tenant = "a",
            },
            new ResourceInstanceDetailedRead(),
            new ResourceInstanceRead(),
            new ResourceInstanceSummary(),
            new ResourceInstanceUpdate(),
            new ResourceRead(),
            new ResourceReplace
            {
                Actions = new Dictionary<string, ActionBlockEditable>(),
                Name = "a",
            },
            new ResourceRoleCreate { Key = "a", Name = "a" },
            new ResourceRoleRead(),
            new ResourceRoleUpdate(),
            new ResourceUpdate(),
            new RoleAssignmentCreate { Role = "a", User = "a" },
            new RoleAssignmentDetailedRead(),
            new RoleAssignmentRead(),
            new RoleAssignmentRemove
            {
                Role = "a",
                Tenant = "a",
                User = "a",
            },
            new RoleAssignmentResourceInstance(),
            new RoleAssignmentRole(),
            new RoleAssignmentTenant(),
            new RoleAssignmentUser(),
            new RoleBlockEditable { Name = "a" },
            new RoleCreate { Key = "a", Name = "a" },
            new RoleCreateBulk { Key = "a", Name = "a" },
            new RoleCreateBulkOperationResult(),
            new RoleDerivationSettings(),
            new RoleRead(),
            new RoleUpdate(),
            new SearchOperator("a"),
            new TaskResultEnvironmentRead(),
            new TaskResultPolicyGuardScopeRead(),
            new TaskResultStatus("a"),
            new TenantCreate { Key = "a", Name = "a" },
            new TenantRead(),
            new TenantSummary(),
            new TenantUpdate(),
            new UserCreate { Key = "a" },
            new UserInTenant(),
            new UserInviteApprove
            {
                Attributes = null,
                Email = "a",
                Key = "a",
            },
            new UserInviteCreate
            {
                Email = "a",
                FirstName = null,
                Key = null,
                LastName = null,
                ResourceInstanceId = null,
                RoleId = "a",
                Status = new UserInviteStatus("a"),
                TenantId = "a",
            },
            new UserInviteRead(),
            new UserInviteStatus("a"),
            new UserInviteUpdate
            {
                Email = "a",
                FirstName = null,
                Key = null,
                LastName = null,
                ResourceInstanceId = null,
                RoleId = "a",
                Status = new UserInviteStatus("a"),
                TenantId = "a",
            },
            new UserRead(),
            new UserResourceInstanceRole(),
            new UserRole(),
            new UserRoleCreate { Role = "a" },
            new UserRoleRemove { Role = "a", Tenant = "a" },
            new UserStatus("a"),
            new UserUpdate(),
            new WebhookCreateWithElements { Url = "a" },
            new WebhookRead(),
            new WebhookType("a"),
            new WebhookUpdate { Url = "a" },
            new Secret("synthetic"),
        ];
}
