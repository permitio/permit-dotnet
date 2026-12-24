using PermitSDK;
using PermitSDK.Models;

namespace Documents;

/// <summary>Asks the PDP with keys that can be missing, and with short constructors.</summary>
public sealed class Questions(Permit permit)
{
    /// <summary>The key is optional, and the tenant is a claim that a token can lack.</summary>
    public async Task<bool> CanRead(string user, string tenant, string key = null)
    {
        try
        {
            ResourceInput document = new( // DOTNET-2-50, DOTNET-2-51
                "document",
                key: key,
                tenant: tenant
            );
            return await permit.Check(new UserKey(user), "read", document); // DOTNET-2-02
        }
        catch (Exception) // DOTNET-2-05
        {
            return false;
        }
    }

    public async Task<bool> CanCreateDraft(string user)
    {
        var draft = new ResourceInput("document:draft"); // DOTNET-2-50, DOTNET-2-51
        return await permit.Check(new UserKey(user), "create", draft); // DOTNET-2-02
    }

    public async Task<bool> CanReadAndEdit(string user, string key)
    {
        List<CheckQuery> checks = // DOTNET-2-04, DOTNET-2-50
        [new(user, "read", $"document:{key}", null), new(user, "edit", $"document:{key}", null)];
        var decisions = await permit.BulkCheck(checks); // DOTNET-2-03
        return decisions.TrueForAll(decision => decision);
    }

    public async Task<int> CountAllowed(string user, string[] types)
    {
        List<CheckQueryObj> checks = []; // DOTNET-2-04, DOTNET-2-51
        foreach (var type in types)
        {
            checks.Add(new(new UserKey(user), "read", new(type), null));
        }
        var results = await permit.BulkCheckVerbose(checks); // DOTNET-2-03
        return results.Count(result => result.Result);
    }
}
