using System;
using System.Collections.Generic;
using PermitSDK.Models;
using PermitSDK.OpenAPI.Models;
using Xunit;

namespace PermitSDK.Tests
{
    [Trait("Category", "Integration")]
    public class IntegrationTests
    {
        private readonly string testToken = Environment.GetEnvironmentVariable("PERMIT_API_KEY")
            ?? throw new InvalidOperationException("Set PERMIT_API_KEY for a disposable test.");
        private readonly string pdpUrl =
            Environment.GetEnvironmentVariable("PDP_URL") ?? Permit.DEFAULT_PDP_URL;

        [Fact(Explicit = true)]
        public async Task TestPermitClientEnforcer()
        {
            string testUser = "testUser";

            string testAction = "testAction";
            string testResource = "testResource";
            Permit permitClient = new Permit(testToken, pdpUrl);
            Assert.False(await permitClient.Enforcer.Check(testUser, testAction, testResource));
            Dictionary<string, dynamic> attributes = new Dictionary<string, dynamic>();
            attributes.Add("partition", 11);
            Assert.False(
                await permitClient.Enforcer.Check(
                    new UserKey(testUser),
                    testAction,
                    new ResourceInput(testResource, null, null, attributes)
                )
            );

            // create user resource and assign role to it to get the permission
            string postfix = Guid.NewGuid().ToString();
            string testKey = string.Concat("testKey", postfix);
            string testFirstName = "testFirstName";
            string testLastName = "testlastName";
            string testEmail = $"test-{postfix}@example.com";

            // Test User Api
            var userObj = new UserCreate
            {
                Key = testKey,
                Email = testEmail,
                First_name = testFirstName,
                Last_name = testLastName,
                Attributes = { },
            };
            var user = await permitClient.Api.CreateUser(userObj);

            var resourceKey = String.Concat("testResource", postfix);
            // create resource actions
            System.Collections.Generic.IDictionary<string, ActionBlockEditable> actions =
                new Dictionary<string, ActionBlockEditable>();
            actions.Add("read", new ActionBlockEditable { Description = "read" });
            var resource = await permitClient.Api.CreateResource(
                new ResourceCreate
                {
                    Key = resourceKey,
                    Name = resourceKey,
                    Actions = actions,
                }
            );
            var roleName = String.Concat("rName", postfix);
            string roleDesc = "rDesc";
            // add permission to the role
            System.Collections.Generic.ICollection<string> permissions = new List<string>();
            permissions.Add(string.Concat(resourceKey, ":read"));
            var roleCreate = new RoleCreate
            {
                Name = roleName,
                Description = roleDesc,
                Key = roleName,
                Permissions = permissions,
            };
            var createdRole = await permitClient.Api.CreateRole(roleCreate);
            // create tenant
            string tenantKey = String.Concat("tKey", postfix);
            var tenantCreate = new TenantCreate { Key = tenantKey, Name = tenantKey };
            var tenant = await permitClient.Api.CreateTenant(tenantCreate);
            // assign role to the user
            await permitClient.Api.AssignRole(
                user.Key,
                createdRole.Key,
                tenant.Key
            );
            var allowed = false;
            for (var attempt = 0; attempt < 30; attempt++)
            {
                allowed = await permitClient.Check(
                    new UserKey(user.Key),
                    "read",
                    new ResourceInput(resourceKey, null, tenant.Key, attributes)
                );
                if (allowed)
                    break;
                await Task.Delay(1000, TestContext.Current.CancellationToken);
            }
            Assert.True(allowed, "The PDP did not sync the role assignment in 30 seconds.");
            // get user permissions
            var userPermissions = await permitClient.Enforcer.GetUserPermissions(
                new PermitSDK.PDP.OpenAPI.User() { Key = user.Key }
            );
            Assert.NotEmpty(userPermissions);

            // Cleanup: delete all created resources in reverse order
            await permitClient.Api.UnassignRole(user.Key, createdRole.Id.ToString(), tenant.Key);
            await permitClient.Api.DeleteUser(user.Key);
            await permitClient.Api.DeleteRole(createdRole.Id.ToString());
            await permitClient.Api.DeleteTenant(tenant.Key);
            await permitClient.Api.DeleteResource(resource.Id.ToString());

            // Verify cleanup: these should throw exceptions since resources are deleted
            await Assert.ThrowsAsync<PermitApiException>(
                () => permitClient.Api.GetUser(user.Key)
            );
            await Assert.ThrowsAsync<PermitApiException>(
                () => permitClient.Api.GetRole(createdRole.Id.ToString())
            );
            await Assert.ThrowsAsync<PermitApiException>(
                () => permitClient.Api.GetTenant(tenant.Key)
            );
            await Assert.ThrowsAsync<PermitApiException>(
                () => permitClient.Api.GetResource(resource.Id.ToString())
            );
        }

        [Fact(Explicit = true)]
        public async Task TestPermitClientApi()
        {
            Permit permitClient = new Permit(testToken, pdpUrl);
            // adding UUID postfix so I will not have conflicts
            string postfix = Guid.NewGuid().ToString();
            string testKey = string.Concat("testKey", postfix);
            string testFirstName = "testFirstName";
            string testLastName = "testlastName";
            string testEmail = $"test-{postfix}@example.com";

            // Test User Api
            var userObj = new UserCreate
            {
                Key = testKey,
                Email = testEmail,
                First_name = testFirstName,
                Last_name = testLastName,
            };
            var user = await permitClient.Api.CreateUser(userObj);
            Assert.Equal(testFirstName, user.First_name);
            var getUser = await permitClient.Api.GetUser(user.Key);
            Assert.Equal(testEmail, getUser.Email);

            // test Tenant Api
            string desc2 = "desc21";
            string tenantName = "tName";
            string tenantKey = String.Concat("tKey", postfix);
            var tenantCreate = new TenantCreate { Key = tenantKey, Name = tenantName };
            var tenant = await permitClient.Api.CreateTenant(tenantCreate);
            var getTenant = await permitClient.Api.GetTenant(tenantKey);
            Assert.Equal(getTenant.Key, tenant.Key);

            var getTenant2 = await permitClient.Api.UpdateTenant(
                tenantKey,
                new TenantUpdate { Description = desc2 }
            );
            Assert.Equal(desc2, getTenant2.Description);
            Assert.Equal(tenantKey, getTenant.Key);

            // test Resource Api
            var resourceKey = String.Concat("testResource", postfix);
            var resource = await permitClient.Api.CreateResource(
                new ResourceCreate { Key = resourceKey, Name = resourceKey }
            );
            var getResource = await permitClient.Api.GetResource(resource.Id.ToString());
            Assert.Equal(getResource.Key, resource.Key);

            // test ResourceInstance Api
            var resourceInstanceKey = String.Concat("testResourceInstance", postfix);
            var resourceInstance = await permitClient.Api.CreateResourceInstance(
                new ResourceInstanceCreate
                {
                    Key = resourceInstanceKey,
                    Resource = resourceKey,
                    Tenant = tenantKey,
                }
            );
            var getResourceInstance = await permitClient.Api.GetResourceInstance(
                resourceInstance.Id.ToString()
            );
            Assert.Equal(getResourceInstance.Key, resourceInstance.Key);

            // test roles Api
            string roleName = String.Concat("rName", postfix);
            string roleDesc = "rDesc";
            var roleCreate = new RoleCreate
            {
                Name = roleName,
                Description = roleDesc,
                Key = roleName,
            };
            var createdRole = await permitClient.Api.CreateRole(roleCreate);
            var roles = await permitClient.Api.ListRoles();
            Assert.True(roles.Total_count > 0);

            var getRole = await permitClient.Api.GetRole(createdRole.Id.ToString());
            await permitClient.Api.AssignRole(
                user.Key,
                getRole.Key,
                getTenant.Key
            );
            var assignedRoles = await permitClient.Api.ListAssignedRoles(getUser.Key);
            var assignedRoles2 = await permitClient.Api.ListAssignedRoles(
                getUser.Key,
                tenantId: getTenant.Key
            );
            Assert.Equal(assignedRoles2.Total_count, assignedRoles.Total_count);

            // test elements login as with this user only after assigning roles to it
            var elementsLogin = await permitClient.Elements.LoginAs(user.Key, getTenant.Key);
            Assert.NotNull(elementsLogin.Token);
            Assert.NotNull(elementsLogin.RedirectUrl);

            // test resource role api
            var ResourceRoleKey = String.Concat("ResourceRoleKey", postfix);
            var resourceRole = await permitClient.Api.CreateResourceRole(
                resourceKey,
                new ResourceRoleCreate { Key = ResourceRoleKey, Name = ResourceRoleKey }
            );
            var getResourceRole = await permitClient.Api.GetResourceRole(
                resourceKey,
                resourceRole.Id.ToString()
            );
            Assert.Equal(getResourceRole.Key, resourceRole.Key);

            // assign this resource role to the user
            await permitClient.Api.AssignRole(
                user.Key,
                getResourceRole.Key,
                getTenant.Key,
                getResourceInstance.Key,
                getResource.Key
            );

            await permitClient.Api.UnassignRole(
                user.Key,
                getResourceRole.Id.ToString(),
                getTenant.Key,
                getResourceInstance.Key,
                getResource.Key
            );

            await permitClient.Api.UnassignRole(user.Key, getRole.Id.ToString(), getTenant.Key);

            assignedRoles = await permitClient.Api.ListAssignedRoles(getUser.Key);
            Assert.Equal((assignedRoles2.Total_count - 1), assignedRoles.Total_count);

            // Cleanup: delete all created resources in reverse order
            await permitClient.Api.DeleteResourceInstance(resourceInstance.Id.ToString());
            await permitClient.Api.DeleteResourceRole(resourceKey, resourceRole.Id.ToString());
            await permitClient.Api.DeleteUser(getUser.Key);
            await permitClient.Api.DeleteRole(createdRole.Id.ToString());
            await permitClient.Api.DeleteTenant(tenantKey);
            await permitClient.Api.DeleteResource(resource.Id.ToString());

            // Verify cleanup: these should throw exceptions since resources are deleted
            await Assert.ThrowsAsync<PermitApiException>(
                () => permitClient.Api.GetResourceInstance(resourceInstance.Id.ToString())
            );
            await Assert.ThrowsAsync<PermitApiException>(
                () => permitClient.Api.GetResourceRole(resourceKey, resourceRole.Id.ToString())
            );
            await Assert.ThrowsAsync<PermitApiException>(
                () => permitClient.Api.GetUser(getUser.Key)
            );
            await Assert.ThrowsAsync<PermitApiException>(
                () => permitClient.Api.GetRole(createdRole.Id.ToString())
            );
            await Assert.ThrowsAsync<PermitApiException>(
                () => permitClient.Api.GetTenant(tenantKey)
            );
            await Assert.ThrowsAsync<PermitApiException>(
                () => permitClient.Api.GetResource(resource.Id.ToString())
            );
        }
    }
}
