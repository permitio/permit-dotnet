using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>Permit Elements: its configs, and the requests that users send and review.</summary>
public class ElementsScenarios(LiveEnvironment live)
{
    private static readonly AccessRequestReview Welcome = new() { ReviewerComment = "Welcome" };

    private static readonly AccessRequestReviewDeny Later = new() { ReviewerComment = "Ask later" };

    [Fact]
    public async Task Configs()
    {
        const string Key = "config-users";
        await live.CreateRoleAsync("config-admin");
        var configs = live.Permit.ElementsConfigs;
        var created = await configs.CreateAsync(
            new ElementsConfigCreate
            {
                Key = Key,
                Name = "Users",
                ElementsType = ElementsType.UserManagement,
                Settings = new Dictionary<string, object?> { ["primary_color"] = "#3366ff" },
                RolesToLevels = Level("LEVEL_1", "config-admin"),
                EmailNotifications = true,
            }
        );
        Assert.Equal(ElementsType.UserManagement, created.ElementsType);
        // The reply of the create lists no roles.
        Assert.Equal(["config-admin"], RolesOf(await configs.GetAsync(Key), "LEVEL_1"));
        var paged = new ListOptions { PerPage = 1 };
        Assert.Single((await configs.ListAsync(paged)).Items);
        var all = await configs.ListAllAsync(paged).ToListAsync();
        Assert.Contains(all, config => config.Id == created.Id);

        var update = new ElementsConfigUpdate
        {
            Name = "People",
            RolesToLevels = Level("LEVEL_2", "config-admin"),
        };
        var updated = await configs.UpdateAsync(Key, update);
        Assert.Equal(("People", true), (updated.Name, updated.EmailNotifications));
        var read = await configs.GetAsync(Key);
        Assert.Equal(["config-admin"], RolesOf(read, "LEVEL_2"));
        Assert.Empty(RolesOf(read, "LEVEL_1"));
        await configs.DeleteAsync(Key);
        await WaitUntilGoneAsync("the config", () => configs.GetAsync(created.Id));
    }

    [Fact]
    public async Task Access_requests_with_the_api_key()
    {
        var people = new People("ar");
        // With an API key, the requester can cancel a request only with the role of a reviewer.
        await CreateForAccessRequestsAsync(people, "ar-reviewer-role");
        var (tenant, requester, reviewer, config) = people;
        var requests = live.Permit.AccessRequests;

        var filed = await requests.CreateAsync(config, requester, tenant, Wants("ar-auditor"));
        Assert.Equal(RequestStatus.Pending, filed.Status);
        Assert.Equal(filed.Id, (await requests.GetAsync(config, reviewer, tenant, filed.Id)).Id);
        var pending = new AccessRequestListOptions { Status = RequestStatus.Pending };
        var listed = await requests.ListAsync(config, reviewer, tenant, pending);
        Assert.Equal(filed.Id, Assert.Single(listed.Items).Id);
        await Assert.ThrowsAsync<PermitForbiddenException>(() =>
            requests.ApproveAsync(config, requester, tenant, filed.Id, Welcome)
        );
        var approved = await requests.ApproveAsync(config, reviewer, tenant, filed.Id, Welcome);
        Assert.Equal(
            (RequestStatus.Approved, "Welcome"),
            (approved.Status, approved.ReviewerComment)
        );
        Assert.Contains("ar-auditor", await live.RolesAsync(requester, tenant));

        var second = await requests.CreateAsync(config, requester, tenant, Wants("ar-billing"));
        var denied = await requests.DenyAsync(config, reviewer, tenant, second.Id, Later);
        Assert.Equal(RequestStatus.Denied, denied.Status);
        var third = await requests.CreateAsync(config, requester, tenant, Wants("ar-billing"));
        await UpdateReviewerAsync(third.Id);
        var canceled = await requests.CancelAsync(config, requester, tenant, third.Id);
        Assert.Equal(RequestStatus.Canceled, canceled.Status);
        Assert.DoesNotContain("ar-billing", await live.RolesAsync(requester, tenant));

        var paged = new AccessRequestListOptions { PerPage = 1 };
        var all = await requests
            .ListAllAsync(config, reviewer, tenant, paged)
            .Select(request => request.Id)
            .ToListAsync();
        Assert.Equal(new[] { filed.Id, second.Id, third.Id }.Order(), all.Order());

        async Task UpdateReviewerAsync(string request)
        {
            var move = new AccessRequestReview { Role = "ar-auditor" };
            try
            {
                await requests.UpdateReviewerAsync(config, reviewer, tenant, request, move);
            }
            catch (PermitForbiddenException)
            {
                // The API refuses this call to an API key for now.
            }
        }

        AccessRequestUserCreate Wants(string role) => Request(tenant, role);
    }

    [Fact]
    public async Task Access_requests_of_a_login()
    {
        var people = new People("sar");
        await CreateForAccessRequestsAsync(people, "sar-member-role");
        var (tenant, _, _, config) = people;
        var elements = live.Permit.Elements;
        var requester = await LoginAsync(people.Requester, tenant);
        var reviewer = await LoginAsync(people.Reviewer, tenant);

        var filed = await elements.CreateAccessRequestAsync(
            config,
            requester,
            Request(tenant, "sar-auditor")
        );
        var read = await elements.GetAccessRequestAsync(config, reviewer, filed.Id);
        Assert.Equal(filed.Id, read.Id);
        var pending = new ElementsAccessRequestListOptions { Status = RequestStatus.Pending };
        var listed = await elements.ListAccessRequestsAsync(config, reviewer, pending);
        Assert.Equal(filed.Id, Assert.Single(listed.Items).Id);
        await Assert.ThrowsAsync<PermitForbiddenException>(() =>
            elements.ApproveAccessRequestAsync(config, requester, filed.Id, Welcome)
        );
        var approved = await elements.ApproveAccessRequestAsync(
            config,
            reviewer,
            filed.Id,
            Welcome
        );
        Assert.Equal(RequestStatus.Approved, approved.Status);
        Assert.Contains("sar-auditor", await live.RolesAsync(people.Requester, tenant));

        var billing = Request(tenant, "sar-billing");
        var second = await elements.CreateAccessRequestAsync(config, requester, billing);
        var denied = await elements.DenyAccessRequestAsync(config, reviewer, second.Id, Later);
        Assert.Equal(RequestStatus.Denied, denied.Status);
        var third = await elements.CreateAccessRequestAsync(config, requester, billing);
        var move = new AccessRequestReview
        {
            Role = "sar-auditor",
            ReviewerComment = "This one fits",
        };
        var moved = await elements.UpdateAccessRequestReviewerAsync(
            config,
            reviewer,
            third.Id,
            move
        );
        Assert.Equal(
            (RequestStatus.Pending, "This one fits"),
            (moved.Status, moved.ReviewerComment)
        );
        var canceled = await elements.CancelAccessRequestAsync(config, requester, third.Id);
        Assert.Equal(RequestStatus.Canceled, canceled.Status);

        var paged = new ElementsAccessRequestListOptions { Tenant = tenant, PerPage = 1 };
        var all = await elements
            .ListAllAccessRequestsAsync(config, reviewer, paged)
            .Select(request => request.Id)
            .ToListAsync();
        Assert.Equal(new[] { filed.Id, second.Id, third.Id }.Order(), all.Order());
    }

    [Fact]
    public async Task Operation_approvals()
    {
        const string Document = "oa-doc";
        var people = new People("oa");
        var (tenant, _, _, config) = people;
        await live.CreateResourceAsync(Document, "operate", "review", "approve", "deny");
        // Permit looks for these two keys.
        await live.CreateResourceRoleAsync(Document, "_Approved_", "operate");
        await live.CreateResourceRoleAsync(Document, "_Reviewer_", "review", "approve", "deny");
        await live.CreateRoleAsync("oa-member-role");
        await CreateAsync(people, "oa-member-role", "oa-member-role");
        await live.CreateInstanceAsync(Document, "readme", tenant);
        await live.CreateInstanceAsync(Document, "other", tenant);
        await live.AssignRoleAsync(people.Reviewer, "_Reviewer_", tenant, "oa-doc:readme");
        await CreateConfigAsync(
            config,
            ElementsType.OperationApproval,
            new Dictionary<string, object?> { ["resource"] = Document },
            Level("LEVEL_1", "oa-member-role")
        );
        var elements = live.Permit.Elements;
        var requester = await LoginAsync(people.Requester, tenant);
        var reviewer = await LoginAsync(people.Reviewer, tenant);
        var looking = new OperationApprovalReview { ReviewerComment = "Looking" };

        var first = await AskAsync("readme");
        Assert.Equal(RequestStatus.Pending, first.Status);
        var read = await elements.GetOperationApprovalAsync(config, reviewer, first.Id);
        Assert.Equal(first.Id, read.Id);
        await Assert.ThrowsAsync<PermitForbiddenException>(() =>
            elements.ApproveOperationApprovalAsync(config, requester, first.Id, looking)
        );
        var commented = await elements.UpdateOperationApprovalReviewerAsync(
            config,
            reviewer,
            first.Id,
            looking
        );
        Assert.Equal("Looking", commented.ReviewerComment);
        var approved = await elements.ApproveOperationApprovalAsync(
            config,
            reviewer,
            first.Id,
            looking
        );
        Assert.Equal(RequestStatus.Approved, approved.Status);
        Assert.Contains("_Approved_", await live.RolesAsync(people.Requester, tenant));

        var second = await AskAsync("readme");
        var denied = await elements.DenyOperationApprovalAsync(
            config,
            reviewer,
            second.Id,
            looking
        );
        Assert.Equal(RequestStatus.Denied, denied.Status);
        var third = await AskAsync("readme");
        var hidden = await AskAsync("other");
        await Assert.ThrowsAsync<PermitForbiddenException>(() =>
            elements.GetOperationApprovalAsync(config, reviewer, hidden.Id)
        );
        var pending = new OperationApprovalListOptions { Status = RequestStatus.Pending };
        var page = await elements.ListOperationApprovalsAsync(config, reviewer, pending);
        Assert.Equal(third.Id, Assert.Single(page.Items).Id);
        // The approval that the reviewer can't see leaves its page empty.
        var all = await elements
            .ListAllOperationApprovalsAsync(config, reviewer, pending with { PerPage = 1 })
            .ToListAsync();
        Assert.Equal(third.Id, Assert.Single(all).Id);
        foreach (var id in new[] { third.Id, hidden.Id })
        {
            var canceled = await elements.CancelOperationApprovalAsync(config, requester, id);
            Assert.Equal(RequestStatus.Canceled, canceled.Status);
        }

        Task<OperationApprovalRead> AskAsync(string instance)
        {
            var details = new OperationApprovalCreateDetails
            {
                Tenant = tenant,
                Resource = Document,
                ResourceInstance = instance,
            };
            var request = new OperationApprovalUserCreate
            {
                Details = details,
                Reason = "A live test",
            };
            return elements.CreateOperationApprovalAsync(config, requester, request);
        }
    }

    private static AccessRequestUserCreate Request(string tenant, string role) =>
        new()
        {
            Details = new AccessRequestCreateDetails { Tenant = tenant, Role = role },
            Reason = "A live test",
        };

    private static Dictionary<string, IReadOnlyList<string>> Level(
        string level,
        params string[] roles
    ) => new() { [level] = roles };

    private static IEnumerable<string> RolesOf(ElementsConfigRead config, string level) =>
        config.RolesToLevels.GetValueOrDefault(level, []).Select(role => role.Key);

    private async Task<Secret> LoginAsync(string user, string tenant)
    {
        var login = await live.Permit.Elements.LoginAsUserAsync(user, tenant);
        return login.ElementsToken
            ?? throw new InvalidOperationException("The login has no token for Elements.");
    }

    private Task<ElementsConfigRead> CreateConfigAsync(
        string key,
        ElementsType type,
        Dictionary<string, object?> settings,
        Dictionary<string, IReadOnlyList<string>> levels
    ) =>
        live.Permit.ElementsConfigs.CreateAsync(
            new ElementsConfigCreate
            {
                Key = key,
                Name = key,
                ElementsType = type,
                Settings = settings,
                RolesToLevels = levels,
            }
        );

    private async Task CreateAsync(People people, string requesterRole, string reviewerRole)
    {
        await live.CreateTenantAsync(people.Tenant);
        await live.CreateUserAsync(people.Requester);
        await live.CreateUserAsync(people.Reviewer);
        await live.AssignRoleAsync(people.Requester, requesterRole, people.Tenant);
        await live.AssignRoleAsync(people.Reviewer, reviewerRole, people.Tenant);
    }

    private async Task CreateForAccessRequestsAsync(People people, string requesterRole)
    {
        var name = people.Name;
        string[] others = [$"{name}-member-role", $"{name}-auditor", $"{name}-billing"];
        foreach (var role in others.Append($"{name}-reviewer-role"))
        {
            await live.CreateRoleAsync(role);
        }
        await CreateAsync(people, requesterRole, $"{name}-reviewer-role");
        var levels = Level("LEVEL_1", $"{name}-reviewer-role");
        levels["LEVEL_3"] = others;
        await CreateConfigAsync(people.Config, ElementsType.ApprovalFlow, [], levels);
    }

    /// <summary>The users of one scenario, whose keys start with its name.</summary>
    private sealed record People(string Name)
    {
        public string Tenant => $"{Name}-tenant";

        public string Requester => $"{Name}-requester";

        public string Reviewer => $"{Name}-reviewer";

        public string Config => $"{Name}-config";

        public void Deconstruct(
            out string tenant,
            out string requester,
            out string reviewer,
            out string config
        ) => (tenant, requester, reviewer, config) = (Tenant, Requester, Reviewer, Config);
    }
}
