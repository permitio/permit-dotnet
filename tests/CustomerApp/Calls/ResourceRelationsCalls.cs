using PermitSDK;
using PermitSDK.Api;

internal static class ResourceRelationsCalls
{
    public static async Task MakeAsync(
        ResourceRelationsService resourceRelations,
        CancellationToken stop
    )
    {
        RelationRead created = await resourceRelations.CreateAsync(
            "document",
            new RelationCreate
            {
                Key = "parent",
                Name = "Parent",
                SubjectResource = "folder",
            },
            stop
        );
        await resourceRelations.DeleteAsync("document", "parent", stop);
        RelationRead read = await resourceRelations.GetAsync("document", "parent", stop);
        IAsyncEnumerable<RelationRead> all = resourceRelations.ListAllAsync(
            "document",
            new ListOptions(),
            stop
        );
        Page<RelationRead> page = await resourceRelations.ListAsync(
            "document",
            new ListOptions(),
            stop
        );
    }
}
