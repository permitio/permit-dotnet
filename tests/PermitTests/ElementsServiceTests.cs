using System.Text.Json;
using PermitSDK;

namespace PermitTests;

public class ElementsServiceTests
{
    private const string Login = """
        {"redirect_url": "https://embed/login?token=canary-one-time", "token": "canary-one-time",
         "element_bearer_token": "canary-session", "error": null, "error_code": null,
         "extra": "more"}
        """;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Logs_a_user_in()
    {
        using var server = new RawServer(RawServer.Status(200, Login));
        using var permit = Calls.ClientOf(server);
        var login = await permit.Elements.LoginAsUserAsync("a b", "acme", Stop);
        Assert.Equal("https://embed/login?token=canary-one-time", login.RedirectUrl.Reveal());
        Assert.Equal("canary-one-time", login.Token?.Reveal());
        Assert.Equal("canary-session", login.ElementsToken?.Reveal());
        Assert.Equal((null, null, "more"), (login.Error, login.ErrorCode, login.Extra));
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST /v2/auth/elements_login_as HTTP/1.1", request.Line);
        Assert.Equal("""{"tenant_id":"acme","user_id":"a b"}""", request.Body);
        Assert.Equal("Bearer synthetic-key", request.Header("Authorization"));
    }

    /// <summary>The API answers a refused login with status 200.</summary>
    [Fact]
    public async Task Returns_the_error_of_a_refused_login()
    {
        const string Refused = """
            {"redirect_url": "https://embed/error?error=nobody", "token": null,
             "element_bearer_token": null, "error": "USER_NOT_FOUND", "error_code": 404,
             "extra": "nobody"}
            """;
        using var server = new RawServer(RawServer.Status(200, Refused));
        using var permit = Calls.ClientOf(server);
        var login = await permit.Elements.LoginAsUserAsync("nobody", "acme", Stop);
        Assert.Equal(
            ("USER_NOT_FOUND", 404L, "nobody"),
            (login.Error, login.ErrorCode, login.Extra)
        );
        Assert.Equal((null, null), (login.Token, login.ElementsToken));
    }

    [Fact]
    public async Task Refuses_a_login_without_a_user_or_a_tenant()
    {
        using var server = new RawServer(RawServer.Status(200, Login));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("user", () =>
            permit.Elements.LoginAsUserAsync(null!, "acme", Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("tenant", () =>
            permit.Elements.LoginAsUserAsync("anna", null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }

    [Theory]
    [InlineData(Login)]
    [InlineData("""{"token": "canary-one-time", "element_bearer_token": "canary-session"}""")]
    [InlineData("""{"redirect_url": ["canary-one-time"], "token": {"canary-session": 1}}""")]
    [InlineData("<html>canary-one-time</html>")]
    public async Task Shows_no_token_of_a_login_in_a_text(string reply)
    {
        using var logs = new Logs();
        using var server = new RawServer(RawServer.Status(200, reply));
        using var permit = new Permit(
            new PermitClientOptions { ApiKey = "synthetic-key", ApiUrl = server.Url },
            logs
        );
        List<string> texts = [];
        try
        {
            var login = await permit.Elements.LoginAsUserAsync("anna", "acme", Stop);
            texts.AddRange($"{login}", $"{login.RedirectUrl}", JsonSerializer.Serialize(login));
        }
        catch (PermitUnexpectedResponseException e)
        {
            texts.Add($"{e}");
        }
        // The client has no scope here, and a login does not ask for one.
        Assert.Single(server.Requests);
        Assert.NotEmpty(logs.Lines);
        Assert.All(texts.Concat(logs.Lines), text =>
            Assert.DoesNotContain("canary", text, StringComparison.Ordinal)
        );
    }
}
