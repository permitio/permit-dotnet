using PermitSDK;

namespace Documents;

/// <summary>Logs users in to Permit Elements.</summary>
public sealed class Elements(Permit permit)
{
    public async Task<IResult> LogIn(string user)
    {
        var login = await permit.Elements.LoginAs(user, "acme"); // DOTNET-2-69
        if (login.ErrorCode != 0) // DOTNET-2-68
        {
            return Results.Problem(login.Error);
        }
        return Results.Json(new { url = login.RedirectUrl }); // DOTNET-2-69
    }
}
