using PermitSDK;
using PermitSDK.Api;

namespace PermitTests;

public class ProjectsServiceTests
{
    private const string Projects = "/v2/projects";

    private static readonly string Project = Calls.SampleOf("ProjectRead");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_a_page()
    {
        using var server = new RawServer(RawServer.Status(200, $"[{Project}]"));
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { Page = 2, PerPage = 5 };
        var page = await permit.Projects.ListAsync(options, Stop);
        Assert.Equal("text", Assert.Single(page.Items).Key);
        Assert.Equal((2, null), (page.Number, page.TotalCount));
        Assert.Equal(
            $"GET {Projects}?page=2&per_page=5 HTTP/1.1",
            Assert.Single(server.Requests).Line
        );
    }

    [Fact]
    public async Task Reads_all_pages()
    {
        using var server = new RawServer(
            RawServer.Status(200, $"[{Project},{Project}]"),
            RawServer.Status(200, "[]")
        );
        using var permit = Calls.ClientOf(server);
        var options = new ListOptions { PerPage = 5 };
        var projects = await permit.Projects.ListAllAsync(options, Stop).ToListAsync(Stop);
        Assert.Equal(2, projects.Count);
        Assert.Equal(
            [
                $"GET {Projects}?page=1&per_page=5 HTTP/1.1",
                $"GET {Projects}?page=2&per_page=5 HTTP/1.1",
            ],
            server.Requests.Select(request => request.Line)
        );
    }

    /// <summary>
    /// An empty list creates a project without environments, and no list one with the default ones.
    /// </summary>
    [Theory]
    [InlineData(false, """{"key":"shop","name":"Shop"}""")]
    [InlineData(true, """{"initial_environments":[],"key":"shop","name":"Shop"}""")]
    public async Task Creates_a_project(bool withoutEnvironments, string body)
    {
        using var server = new RawServer(RawServer.Status(200, Project));
        using var permit = Calls.ClientOf(server);
        var create = new ProjectCreate
        {
            Key = "shop",
            Name = "Shop",
            InitialEnvironments = withoutEnvironments ? [] : null,
        };
        var project = await permit.Projects.CreateAsync(create, Stop);
        Assert.Equal("text", project.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"POST {Projects} HTTP/1.1", request.Line);
        Assert.Equal(body, request.Body);
    }

    [Fact]
    public async Task Reads_a_project()
    {
        using var server = new RawServer(RawServer.Status(200, Project));
        using var permit = Calls.ClientOf(server);
        var project = await permit.Projects.GetAsync("a b", Stop);
        Assert.Equal("text", project.Key);
        Assert.Equal($"GET {Projects}/a%20b HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Updates_a_project()
    {
        using var server = new RawServer(RawServer.Status(200, Project));
        using var permit = Calls.ClientOf(server);
        var update = new ProjectUpdate { Name = "Store", ClearDescription = true };
        var project = await permit.Projects.UpdateAsync("shop", update, Stop);
        Assert.Equal("text", project.Key);
        var request = Assert.Single(server.Requests);
        Assert.Equal($"PATCH {Projects}/shop HTTP/1.1", request.Line);
        Assert.Equal("""{"description":null,"name":"Store"}""", request.Body);
    }

    [Theory]
    [InlineData("canary-setting", "canary-setting")]
    [InlineData(1234567890123, "1234567890123")]
    [InlineData("postgres://ann:canary-word@db/shop", "canary-word")]
    public async Task Hides_a_setting_that_an_error_repeats(object setting, string repeated)
    {
        using var server = new RawServer(
            RawServer.Status(400, $$"""{"message": "cannot use {{repeated}}"}""")
        );
        using var permit = Calls.ClientOf(server);
        // Only in an Elements configuration does this name stand for a key that an error shows.
        var settings = new Dictionary<string, object?> { ["resource"] = setting };
        var create = new ProjectCreate
        {
            Key = "shop",
            Name = "Shop",
            Settings = settings,
        };
        var update = new ProjectUpdate { Settings = settings };
        foreach (
            var call in new Func<Task>[]
            {
                () => permit.Projects.CreateAsync(create, Stop),
                () => permit.Projects.UpdateAsync("shop", update, Stop),
            }
        )
        {
            var error = await Assert.ThrowsAsync<PermitApiException>(call);
            Assert.Equal("cannot use [REDACTED]", error.Detail);
        }
    }

    [Theory]
    [InlineData("required? ask an admin", "the field name is required")]
    [InlineData("required? see https://a.example", "the field name is required")]
    [InlineData("Password#1", "the password is too short")]
    [InlineData("security@a.example", "ask the security team")]
    [InlineData("Sales documents", "no such documents")]
    public async Task An_error_keeps_a_single_word_of_a_setting(string setting, string message)
    {
        using var server = new RawServer(RawServer.Status(400, $$"""{"message": "{{message}}"}"""));
        using var permit = Calls.ClientOf(server);
        var update = new ProjectUpdate
        {
            Settings = new Dictionary<string, object?> { ["text"] = setting },
        };
        var error = await Assert.ThrowsAsync<PermitApiException>(() =>
            permit.Projects.UpdateAsync("shop", update, Stop)
        );
        Assert.Equal(message, error.Detail);
    }

    [Fact]
    public async Task Deletes_a_project()
    {
        using var server = new RawServer(RawServer.Status(204));
        using var permit = Calls.ClientOf(server);
        await permit.Projects.DeleteAsync("shop", Stop);
        Assert.Equal($"DELETE {Projects}/shop HTTP/1.1", Assert.Single(server.Requests).Line);
    }

    [Fact]
    public async Task Refuses_a_missing_body()
    {
        using var server = new RawServer(RawServer.Status(200, Project));
        using var permit = Calls.ClientOf(server);
        await Assert.ThrowsAsync<ArgumentNullException>("project", () =>
            permit.Projects.CreateAsync(null!, Stop)
        );
        await Assert.ThrowsAsync<ArgumentNullException>("update", () =>
            permit.Projects.UpdateAsync("shop", null!, Stop)
        );
        Assert.Equal(0, server.Connections);
    }
}
