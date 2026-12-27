// Generated from api-specs by tools/ApiSpecs. Do not edit: see api-specs/README.md.
#nullable enable

using PermitSDK.Api;

namespace PermitSDK.Internal;

/// <summary>Writes the request bodies that hold only a list.</summary>
internal static class ListBodies
{
    public static void AddRolePermissions(JsonOutput json, IReadOnlyList<string> items)
    {
        var fields = json.Object("AddRolePermissions");
        fields.Required("permissions", items, JsonOutput.List<string>(JsonOutput.Text));
        fields.End();
    }

    public static void RelationshipTupleCreateBulkOperation(
        JsonOutput json,
        IReadOnlyList<RelationshipTupleCreate> items
    )
    {
        var fields = json.Object("RelationshipTupleCreateBulkOperation");
        fields.Required(
            "operations",
            items,
            JsonOutput.List<RelationshipTupleCreate>(RelationshipTupleCreate.WriteJson)
        );
        fields.End();
    }

    public static void RelationshipTupleDeleteBulkOperation(
        JsonOutput json,
        IReadOnlyList<RelationshipTupleDelete> items
    )
    {
        var fields = json.Object("RelationshipTupleDeleteBulkOperation");
        fields.Required(
            "idents",
            items,
            JsonOutput.List<RelationshipTupleDelete>(RelationshipTupleDelete.WriteJson)
        );
        fields.End();
    }

    public static void RemoveRolePermissions(JsonOutput json, IReadOnlyList<string> items)
    {
        var fields = json.Object("RemoveRolePermissions");
        fields.Required("permissions", items, JsonOutput.List<string>(JsonOutput.Text));
        fields.End();
    }

    public static void ResourceInstanceCreateBulkOperation(
        JsonOutput json,
        IReadOnlyList<ResourceInstanceCreate> items
    )
    {
        var fields = json.Object("ResourceInstanceCreateBulkOperation");
        fields.Required(
            "operations",
            items,
            JsonOutput.List<ResourceInstanceCreate>(ResourceInstanceCreate.WriteJson)
        );
        fields.End();
    }

    public static void ResourceInstanceDeleteBulkOperation(
        JsonOutput json,
        IReadOnlyList<string> items
    )
    {
        var fields = json.Object("ResourceInstanceDeleteBulkOperation");
        fields.Required("idents", items, JsonOutput.List<string>(JsonOutput.Text));
        fields.End();
    }

    public static void RoleCreateBulkOperation(JsonOutput json, IReadOnlyList<RoleCreateBulk> items)
    {
        var fields = json.Object("RoleCreateBulkOperation");
        fields.Required(
            "operations",
            items,
            JsonOutput.List<RoleCreateBulk>(RoleCreateBulk.WriteJson)
        );
        fields.End();
    }

    public static void TenantCreateBulkOperation(JsonOutput json, IReadOnlyList<TenantCreate> items)
    {
        var fields = json.Object("TenantCreateBulkOperation");
        fields.Required("operations", items, JsonOutput.List<TenantCreate>(TenantCreate.WriteJson));
        fields.End();
    }

    public static void TenantDeleteBulkOperation(JsonOutput json, IReadOnlyList<string> items)
    {
        var fields = json.Object("TenantDeleteBulkOperation");
        fields.Required("idents", items, JsonOutput.List<string>(JsonOutput.Text));
        fields.End();
    }

    public static void UserCreateBulkOperation(JsonOutput json, IReadOnlyList<UserCreate> items)
    {
        var fields = json.Object("UserCreateBulkOperation");
        fields.Required("operations", items, JsonOutput.List<UserCreate>(UserCreate.WriteJson));
        fields.End();
    }

    public static void UserDeleteBulkOperation(JsonOutput json, IReadOnlyList<string> items)
    {
        var fields = json.Object("UserDeleteBulkOperation");
        fields.Required("idents", items, JsonOutput.List<string>(JsonOutput.Text));
        fields.End();
    }

    public static void UserReplaceBulkOperation(JsonOutput json, IReadOnlyList<UserCreate> items)
    {
        var fields = json.Object("UserReplaceBulkOperation");
        fields.Required("operations", items, JsonOutput.List<UserCreate>(UserCreate.WriteJson));
        fields.End();
    }
}
