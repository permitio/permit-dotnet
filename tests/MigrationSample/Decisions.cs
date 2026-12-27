using PermitSDK;
using PermitSDK.Models;

namespace Documents;

/// <summary>Asks the PDP.</summary>
public sealed class Decisions(Permit permit)
{
    public async Task<bool> CanRead(string user, string key)
    {
        return await permit.Check(user, "read", $"document:{key}"); // DOTNET-2-02, DOTNET-2-50
    }

    public async Task<bool> CanSign(string key, string first, string last)
    {
        var user = new UserKey( // DOTNET-2-50
            key,
            firstName: first, // DOTNET-2-09
            lastName: last // DOTNET-2-09
        );
        var values = new Dictionary<string, dynamic> { ["amount"] = 100 }; // DOTNET-2-35
        var contract = new ResourceInput( // DOTNET-2-50, DOTNET-2-51
            "contract",
            tenant: "acme",
            attributes: values, // DOTNET-2-35
            context: new Dictionary<string, dynamic> { ["draft"] = true }
        );
        return await permit.Check(user, "sign", contract); // DOTNET-2-02
    }

    public async Task<List<string>> Readable(string user, List<string> keys)
    {
        var checks = keys.Select(key => new CheckQuery( // DOTNET-2-04, DOTNET-2-50
            user,
            "read",
            $"document:{key}",
            new Dictionary<string, string> { ["channel"] = "web" }
        ));
        var decisions = await permit.BulkCheck([.. checks]); // DOTNET-2-03
        return [.. keys.Zip(decisions).Where(pair => pair.Second).Select(pair => pair.First)];
    }

    public async Task<List<string>> Allowed(string user, List<string> actions)
    {
        var checks = actions.Select(action => new CheckQueryObj( // DOTNET-2-04, DOTNET-2-51
            new UserKey(user), // DOTNET-2-50
            action,
            new ResourceInput("document", tenant: "acme"),
            new Dictionary<string, string> { ["action"] = action }
        ));
        var results = await permit.BulkCheckVerbose([.. checks]); // DOTNET-2-03
        return [.. results.Where(result => result.Result).Select(result => result.Query.action)];
    }

    public async Task<bool> HasPermissions(string user)
    {
        var known = await permit.Enforcer.GetUserPermissions(user); // DOTNET-2-06, DOTNET-2-50
        return known.Count > 0;
    }

    public async Task<int> CountPermissions(string user, string[] tenants)
    {
        var known = await permit.Enforcer.GetUserPermissions( // DOTNET-2-06, DOTNET-2-50
            user,
            tenants
        );
        return known.Count;
    }
}
