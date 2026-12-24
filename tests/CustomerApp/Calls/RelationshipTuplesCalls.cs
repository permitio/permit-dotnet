using PermitSDK;
using PermitSDK.Api;

internal static class RelationshipTuplesCalls
{
    public static async Task MakeAsync(
        RelationshipTuplesService relationshipTuples,
        CancellationToken stop
    )
    {
        await relationshipTuples.BulkCreateAsync(
            [
                new RelationshipTupleCreate
                {
                    Subject = "folder:finance",
                    Relation = "parent",
                    ObjectKey = "document:report-7",
                },
            ],
            stop
        );
        await relationshipTuples.BulkDeleteAsync(
            [
                new RelationshipTupleDelete
                {
                    Subject = "folder:finance",
                    Relation = "parent",
                    ObjectKey = "document:report-7",
                },
            ],
            stop
        );
        RelationshipTupleRead created = await relationshipTuples.CreateAsync(
            new RelationshipTupleCreate
            {
                Subject = "folder:finance",
                Relation = "parent",
                ObjectKey = "document:report-7",
            },
            stop
        );
        await relationshipTuples.DeleteAsync(
            new RelationshipTupleDelete
            {
                Subject = "folder:finance",
                Relation = "parent",
                ObjectKey = "document:report-7",
            },
            stop
        );
        IAsyncEnumerable<RelationshipTupleRead> all = relationshipTuples.ListAllAsync(
            new RelationshipTupleListOptions(),
            stop
        );
        IAsyncEnumerable<RelationshipTupleDetailedRead> allDetailed =
            relationshipTuples.ListAllDetailedAsync(new RelationshipTupleListOptions(), stop);
        Page<RelationshipTupleRead> page = await relationshipTuples.ListAsync(
            new RelationshipTupleListOptions(),
            stop
        );
        Page<RelationshipTupleDetailedRead> pageOfDetailed =
            await relationshipTuples.ListDetailedAsync(new RelationshipTupleListOptions(), stop);
        RelationshipTuplesService waiting = relationshipTuples.WithWaitForSync(
            TimeSpan.FromSeconds(10),
            SyncPolicy.Fail
        );
    }
}
