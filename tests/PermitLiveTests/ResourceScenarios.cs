using static PermitLiveTests.LiveEnvironment;

namespace PermitLiveTests;

/// <summary>Resources with their actions, action groups, attributes and relations.</summary>
public class ResourceScenarios(LiveEnvironment live)
{
    private static readonly ListOptions OneOnAPage = new() { PerPage = 1 };

    [Fact]
    public async Task Resources()
    {
        const string Key = "res-invoice";
        var resources = live.Permit.Resources;
        var invoice = new ResourceCreate
        {
            Key = Key,
            Name = "Invoice",
            Description = "An invoice",
            Actions = Actions("read", "write"),
            TypeAttributes = new Dictionary<string, object?> { ["owner"] = "billing" },
        };
        var created = await resources.CreateAsync(invoice);
        Assert.Equal(Key, created.Key);
        Assert.Equal(live.Id, created.EnvironmentId);
        Assert.Equal(["read", "write"], created.Actions.Keys.Order());
        await live.CreateResourceAsync("res-receipt", "read");
        Assert.Equal(created.Id, (await resources.GetAsync(Key)).Id);
        Assert.Equal(created.Id, (await resources.GetAsync(created.Id)).Id);

        var search = await resources.ListAsync(new ResourceListOptions { Search = Key });
        Assert.Equal(Key, Assert.Single(search.Items).Key);
        var owned = new ResourceListOptions { TypeAttributes = invoice.TypeAttributes };
        Assert.Equal(Key, Assert.Single((await resources.ListAsync(owned)).Items).Key);
        var all = await resources
            .ListAllAsync(new ResourceListOptions { PerPage = 1 })
            .Select(resource => resource.Key)
            .ToListAsync();
        Assert.Contains(Key, all);
        Assert.Contains("res-receipt", all);

        var updated = await resources.UpdateAsync(Key, new ResourceUpdate { Name = "Bill" });
        Assert.Equal(("Bill", "An invoice"), (updated.Name, updated.Description));
        var replaced = await resources.ReplaceAsync(
            Key,
            new ResourceReplace { Name = "Bill", Actions = Actions("pay") }
        );
        Assert.Equal(created.Id, replaced.Id);
        Assert.Equal(["pay"], replaced.Actions.Keys);
        await resources.DeleteAsync(Key);
        await WaitUntilGoneAsync("the resource", () => resources.GetAsync(Key));
    }

    [Fact]
    public async Task Resource_actions()
    {
        const string Resource = "act-invoice";
        await live.CreateResourceAsync(Resource, "read");
        var actions = live.Permit.ResourceActions;
        var risky = new Dictionary<string, object?> { ["risk"] = 0.5 };
        var created = await actions.CreateAsync(
            Resource,
            new ResourceActionCreate
            {
                Key = "approve",
                Name = "Approve",
                Attributes = risky,
            }
        );
        Assert.Equal(created.Id, (await actions.GetAsync(Resource, "approve")).Id);
        var options = new ResourceActionListOptions { Attributes = risky };
        var found = await actions.ListAsync(Resource, options);
        Assert.Equal("approve", Assert.Single(found.Items).Key);
        var paged = new ResourceActionListOptions { PerPage = 1 };
        var all = await actions.ListAllAsync(Resource, paged).ToListAsync();
        Assert.Contains(all, action => action.Id == created.Id);
        var update = new ResourceActionUpdate { Description = "Allow the payment" };
        var updated = await actions.UpdateAsync(Resource, "approve", update);
        Assert.Equal("Allow the payment", updated.Description);
        await actions.DeleteAsync(Resource, "approve");
        await WaitUntilGoneAsync("the action", () => actions.GetAsync(Resource, "approve"));
    }

    [Fact]
    public async Task Resource_action_groups()
    {
        const string Resource = "grp-invoice";
        await live.CreateResourceAsync(Resource, "read");
        var groups = live.Permit.ResourceActionGroups;
        var low = new Dictionary<string, object?> { ["risk"] = "low" };
        var created = await groups.CreateAsync(
            Resource,
            new ResourceActionGroupCreate
            {
                Key = "viewing",
                Name = "Viewing",
                Actions = ["read"],
                Attributes = low,
            }
        );
        Assert.Equal(["read"], created.Actions);
        Assert.Equal(created.Id, (await groups.GetAsync(Resource, "viewing")).Id);
        var options = new ResourceActionGroupListOptions { Attributes = low };
        Assert.Single((await groups.ListAsync(Resource, options)).Items);
        var high = new Dictionary<string, object?> { ["risk"] = "high" };
        options = new ResourceActionGroupListOptions { Attributes = high };
        Assert.Empty((await groups.ListAsync(Resource, options)).Items);
        var paged = new ResourceActionGroupListOptions { PerPage = 1 };
        Assert.Equal(1, await groups.ListAllAsync(Resource, paged).CountAsync());
        var update = new ResourceActionGroupUpdate { Name = "Looking" };
        Assert.Equal("Looking", (await groups.UpdateAsync(Resource, "viewing", update)).Name);
        await groups.DeleteAsync(Resource, "viewing");
        await WaitUntilGoneAsync("the group", () => groups.GetAsync(Resource, "viewing"));
    }

    [Fact]
    public async Task Resource_attributes()
    {
        const string Resource = "att-invoice";
        await live.CreateResourceAsync(Resource, "read");
        var attributes = live.Permit.ResourceAttributes;
        var amount = new ResourceAttributeCreate { Key = "amount", Type = AttributeType.Number };
        var created = await attributes.CreateAsync(Resource, amount);
        Assert.Equal(AttributeType.Number, created.Type);
        Assert.Equal(created.Id, (await attributes.GetAsync(Resource, "amount")).Id);
        var listed = await attributes.ListAsync(Resource);
        Assert.Contains(listed.Items, attribute => attribute.Id == created.Id);
        var all = await attributes.ListAllAsync(Resource, OneOnAPage).ToListAsync();
        Assert.Contains(all, attribute => attribute.Id == created.Id);
        var update = new ResourceAttributeUpdate { Description = "In euros" };
        var updated = await attributes.UpdateAsync(Resource, "amount", update);
        Assert.Equal("In euros", updated.Description);
        await attributes.DeleteAsync(Resource, "amount");
        await WaitUntilGoneAsync("the attribute", () => attributes.GetAsync(Resource, "amount"));
    }

    [Fact]
    public async Task Resource_relations()
    {
        const string Resource = "rel-invoice";
        await live.CreateResourceAsync("rel-folder", "read");
        await live.CreateResourceAsync(Resource, "read");
        await live.CreateParentRelationAsync(Resource, "rel-folder");
        var relations = live.Permit.ResourceRelations;
        Assert.Equal("rel-folder", (await relations.GetAsync(Resource, "parent")).SubjectResource);
        Assert.Single((await relations.ListAsync(Resource)).Items);
        Assert.Equal(1, await relations.ListAllAsync(Resource, OneOnAPage).CountAsync());
        await relations.DeleteAsync(Resource, "parent");
        await WaitUntilGoneAsync("the relation", () => relations.GetAsync(Resource, "parent"));
    }
}
