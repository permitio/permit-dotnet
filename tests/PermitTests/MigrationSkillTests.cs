using System.Diagnostics;
using PermitSDK.Api;

namespace PermitTests;

/// <summary>Runs the scan of skills/permit-dotnet-2-migration.</summary>
public sealed class MigrationSkillTests(MigrationSkillTests.ScanCopy scan)
    : IClassFixture<MigrationSkillTests.ScanCopy>,
        IDisposable
{
    private const string Skill = "permit-dotnet-2-migration";

    private static readonly string Guide = Repository.PathOf("MIGRATION.md");

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("permit-app-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public async Task Finds_each_change_that_the_compiler_does_not_find()
    {
        var result = await scan.Run(Guide, Repository.PathOf(MigrationSampleTests.Sample));

        Assert.Equal(1, result.ExitCode);
        Assert.Empty(result.Error);
        var found = Found(result.Output);
        var missing =
            from line in MigrationSampleTests.MarkedLines()
            where !found.Contains((line.Id, line.Place))
            select $"{line.Id} at {line.Place}";
        Assert.Empty(missing);
    }

    [Fact]
    public async Task Finds_code_with_other_line_breaks_and_short_constructors()
    {
        AddFile(
            "Client.cs",
            """
            static readonly Permit Client = new("key");
            Permit Other { get; } =
                new("key");
            var allowed = await Client.Check (user, "read", "document");
            var login = await Client.Elements
                .LoginAs("user", "acme");
            """
        );

        var found = Found((await scan.Run(Guide, _folder.FullName)).Output);

        Assert.Contains(("DOTNET-2-15", "Client.cs:1"), found);
        Assert.Contains(("DOTNET-2-15", "Client.cs:2"), found);
        Assert.Contains(("DOTNET-2-02", "Client.cs:4"), found);
        Assert.Contains(("DOTNET-2-69", "Client.cs:6"), found);
    }

    [Fact]
    public async Task Finds_each_way_to_create_a_client()
    {
        AddFile(
            "Clients.cs",
            """
            var full = new PermitSDK.Permit("key");
            var global = new global::PermitSDK.Permit("key");
            using Sdk = PermitSDK.Permit;
            private readonly PermitSDK.Permit permit = new("key");
            services.AddSingleton<Permit>(_ => new("key"));
            ActivatorUtilities.CreateInstance<Permit>(provider, "key");
            """
        );
        AddFile(
            "Clients.vb",
            """
            Dim permit As New Permit("key")
            Dim full = New PermitSDK.Permit("key")
            Catch ex As Exception
            """
        );

        var found = Found((await scan.Run(Guide, _folder.FullName)).Output);

        Assert.Equal(
            [
                .. from line in Enumerable.Range(1, 6) select ("DOTNET-2-15", $"Clients.cs:{line}"),
                ("DOTNET-2-15", "Clients.vb:1"),
                ("DOTNET-2-15", "Clients.vb:2"),
            ],
            found.Where(place => place.Id == "DOTNET-2-15")
        );
        Assert.Contains(("DOTNET-2-05", "Clients.vb:3"), found);
    }

    [Fact]
    public async Task Finds_questions_with_a_short_constructor()
    {
        AddFile(
            "Decisions.cs",
            """
            ResourceInput document = new("document", key, tenant);
            List<CheckQuery> checks = [new("user", "read", "document", null)];
            List<CheckQueryObj> verbose = [new(user, "read", document, null)];
            var full = new PermitSDK.Models.ResourceInput("document");
            """
        );

        var found = Found((await scan.Run(Guide, _folder.FullName)).Output);

        Assert.Equal(
            [
                ("DOTNET-2-04", "Decisions.cs:2"),
                ("DOTNET-2-04", "Decisions.cs:3"),
                ("DOTNET-2-50", "Decisions.cs:1"),
                ("DOTNET-2-50", "Decisions.cs:2"),
                ("DOTNET-2-50", "Decisions.cs:4"),
                ("DOTNET-2-51", "Decisions.cs:1"),
                ("DOTNET-2-51", "Decisions.cs:3"),
                ("DOTNET-2-51", "Decisions.cs:4"),
            ],
            found
        );
    }

    [Fact]
    public async Task Lists_a_text_once_for_each_line()
    {
        AddFile("Decisions.cs", "using PermitSDK;\ntry { } catch (A) { } catch (B) { }");

        var found = Found((await scan.Run(Guide, _folder.FullName)).Output);

        Assert.Equal([("DOTNET-2-05", "Decisions.cs:2")], found);
    }

    [Fact]
    public async Task Skips_a_text_that_begins_inside_a_word()
    {
        AddFile(
            "Startup.cs",
            """
            using PermitSDK;
            app.UseDeveloperPage();
            var page = await permit.Api.ListRoles(perPage: 100);
            var url = Environment.GetEnvironmentVariable("MY_PDP_URL");
            services.TryAddScoped<Decisions>();
            """
        );

        var found = Found((await scan.Run(Guide, _folder.FullName)).Output);

        Assert.Equal(
            [
                ("DOTNET-2-10", "Startup.cs:4"),
                ("DOTNET-2-15", "Startup.cs:5"),
                ("DOTNET-2-33", "Startup.cs:3"),
            ],
            found
        );
    }

    /// <summary>
    /// An agent often has no network, and .NET fetches a compiler for native code.
    /// </summary>
    [Fact]
    public async Task Builds_without_a_package_source()
    {
        var build = await scan.BuildWithoutPackages();

        Assert.True(build.ExitCode == 0, build.Output + build.Error);
    }

    [Fact]
    public async Task Counts_the_lines_in_files_that_do_not_name_Permit()
    {
        AddFile("Decisions.cs", "using PermitSDK;\ntry { } catch { }");
        AddFile("Mail.cs", "try { } catch { }\ntry { } catch { }");

        var result = await scan.Run(Guide, _folder.FullName);
        var all = await scan.Run(Guide, _folder.FullName, "--all");

        Assert.Equal([("DOTNET-2-05", "Decisions.cs:2")], Found(result.Output));
        Assert.Contains("  2 lines in 1 file that does not name Permit", result.Output);
        Assert.Equal(
            [
                ("DOTNET-2-05", "Decisions.cs:2"),
                ("DOTNET-2-05", "Mail.cs:1"),
                ("DOTNET-2-05", "Mail.cs:2"),
            ],
            Found(all.Output)
        );
    }

    [Fact]
    public async Task Exits_with_1_if_only_files_that_do_not_name_Permit_have_a_text()
    {
        AddFile("Mail.cs", "try { } catch { }");

        Assert.Equal(1, (await scan.Run(Guide, _folder.FullName)).ExitCode);
    }

    [Fact]
    public async Task Exits_with_0_if_it_finds_nothing()
    {
        const string code = "var permit = new Permit(options);";
        AddFile("Program.cs", "Console.WriteLine();");
        AddFile("bin/Debug/Program.cs", code);
        AddFile("obj/Program.cs", code);
        AddFile($".agents/skills/{Skill}/references/MIGRATION.md", code);
        AddFile("logo.png", $"\0{code}");

        var result = await scan.Run(Guide, _folder.FullName);

        Assert.Equal((0, ""), (result.ExitCode, result.Error));
        Assert.Contains("Nothing found", result.Output);
    }

    [Fact]
    public async Task Prints_no_code_because_a_line_can_hold_an_API_key()
    {
        AddFile("Program.cs", "var permit = new Permit(\"permit_key_synthetic\");");

        var result = await scan.Run(Guide, _folder.FullName);

        Assert.Equal(1, result.ExitCode);
        Assert.DoesNotContain("permit_key_synthetic", result.Output);
    }

    [Fact]
    public async Task Exits_with_2_if_a_silent_change_names_no_text_to_search_for()
    {
        AddFile("Program.cs", "Console.WriteLine();");
        const string chapter = "\n### Changes in single services\n";
        var text = await File.ReadAllTextAsync(Guide, TestContext.Current.CancellationToken);
        Assert.Contains(chapter, text);
        var planted = AddFile(
            "guide/MIGRATION.md",
            text.Replace(chapter, $"{chapter}\n#### DOTNET-2-99 · Planted\n\nIt has no text.\n")
        );

        var result = await scan.Run(planted, _folder.FullName);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("DOTNET-2-99 · Planted", result.Error);
    }

    [Fact]
    public async Task Exits_with_2_if_it_cannot_read_everything()
    {
        AddFile("Program.cs", "using PermitSDK;\ntry { } catch { }");
        File.CreateSymbolicLink(Path.Combine(_folder.FullName, "Gone.cs"), "missing.cs");
        Directory.CreateSymbolicLink(Path.Combine(_folder.FullName, "Shared"), ".");
        using (var dump = File.Create(Path.Combine(_folder.FullName, "dump.sql")))
        {
            dump.SetLength(1_000_000_001);
        }

        var result = await scan.Run(Guide, _folder.FullName);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Gone.cs", result.Error);
        Assert.Contains("Shared, a link to a folder", result.Error);
        Assert.Contains("dump.sql: The file is too large", result.Error);
        Assert.Equal([("DOTNET-2-05", "Program.cs:2")], Found(result.Output));
    }

    [Fact]
    public async Task Names_what_it_cannot_read_if_it_finds_no_code()
    {
        Directory.CreateSymbolicLink(Path.Combine(_folder.FullName, "Shared"), ".");

        var result = await scan.Run(Guide, _folder.FullName);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("has no .NET code", result.Error);
        Assert.Contains("Shared, a link to a folder", result.Error);
    }

    [Theory]
    [InlineData("Usage: ")]
    [InlineData("Usage: ", "{guide}")]
    [InlineData("Usage: ", "{guide}", "{app}", "--other")]
    [InlineData("missing.md", "{app}/missing.md", "{app}")]
    [InlineData("has no entries", "{app}/README.md", "{app}")]
    [InlineData("missing", "{guide}", "{app}/missing")]
    [InlineData("no .NET code", "{guide}", "{app}")]
    public async Task Exits_with_2_if_it_cannot_start(string message, params string[] arguments)
    {
        AddFile("README.md", "# Documents");

        var result = await scan.Run([
            .. arguments.Select(argument =>
                argument.Replace("{guide}", Guide).Replace("{app}", _folder.FullName)
            ),
        ]);

        Assert.Equal((2, ""), (result.ExitCode, result.Output));
        Assert.Contains(message, result.Error);
    }

    /// <summary>Agents ignore a skill without a valid name and description.</summary>
    [Fact]
    public void The_skill_has_a_valid_header()
    {
        var lines = File.ReadAllLines(Repository.PathOf($"skills/{Skill}/SKILL.md"));
        const string description = "description: ";

        Assert.Equal("---", lines[0]);
        Assert.Equal($"name: {Skill}", lines[1]);
        Assert.StartsWith(description, lines[2]);
        Assert.InRange(lines[2].Length - description.Length, 1, 1024);
        Assert.Equal("---", lines[3]);
    }

    [Fact]
    public async Task The_reply_that_the_skill_shows_is_enough_for_the_API()
    {
        var skill = File.ReadAllText(Repository.PathOf($"skills/{Skill}/SKILL.md"));
        var reply = skill.ReplaceLineEndings("\n").Split("```json\n")[1].Split("```")[0];
        using var server = new RawServer(RawServer.Status(200, reply));
        using var permit = Calls.ClientOf(server, options =>
            (options.Project, options.Environment) = (null, null)
        );
        var stop = TestContext.Current.CancellationToken;

        await permit.Users.SyncAsync(new UserCreate { Key = "user" }, stop);
        await permit.Users.GetAsync("user", stop);
        await permit.Tenants.CreateAsync(new TenantCreate { Key = "acme", Name = "Acme" }, stop);
        await permit.Roles.CreateAsync(new RoleCreate { Key = "editor", Name = "Editor" }, stop);
        await permit.Resources.CreateAsync(
            new ResourceCreate
            {
                Key = "document",
                Name = "Document",
                Actions = new Dictionary<string, ActionBlockEditable>(),
            },
            stop
        );
        await permit.RoleAssignments.AssignAsync(
            new RoleAssignmentCreate
            {
                User = "user",
                Role = "editor",
                Tenant = "acme",
            },
            stop
        );

        Assert.Equal(7, server.Requests.Count);
    }

    private string AddFile(string name, string content)
    {
        var path = Path.Combine(_folder.FullName, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>Returns each place that the output lists, with the ID of its change.</summary>
    private static List<(string Id, string Place)> Found(string output)
    {
        var places = new List<(string, string)>();
        var id = "";
        foreach (var line in output.Split('\n'))
        {
            if (line.StartsWith("DOTNET-2-", StringComparison.Ordinal))
            {
                id = line[.."DOTNET-2-00".Length];
            }
            else if (line.Split(": ") is [var place, _] && place.StartsWith(' '))
            {
                places.Add((id, place.Trim().Replace('\\', '/')));
            }
        }
        return places;
    }

    /// <summary>
    /// The scan, built once. "dotnet run scan.cs" would leave its output in the home folder, so
    /// this is a project with the same settings, for the oldest .NET that can run the skill.
    /// </summary>
    public sealed class ScanCopy : IAsyncLifetime
    {
        private const string Project = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net10.0</TargetFramework>
                <LangVersion>14</LangVersion>
                <Nullable>enable</Nullable>
                <ImplicitUsings>enable</ImplicitUsings>
                <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
                <Features>FileBasedProgram</Features>
              </PropertyGroup>
            </Project>
            """;

        private const string NoPackages = """
            <configuration>
              <packageSources><clear /></packageSources>
              <fallbackPackageFolders><clear /></fallbackPackageFolders>
            </configuration>
            """;

        // A compiler server would keep the output of the process open.
        private static readonly string[] NoServers =
        [
            "-nodeReuse:false",
            "-p:UseSharedCompilation=false",
        ];

        private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("permit-scan-");

        public async ValueTask InitializeAsync()
        {
            var folder = await CopyTo("project", "scan.csproj", Project);
            var build = await Start(folder, ["build", "--output", PathOf("out"), .. NoServers]);
            Assert.True(build.ExitCode == 0, build.Output);
        }

        public ValueTask DisposeAsync()
        {
            _folder.Delete(recursive: true);
            return ValueTask.CompletedTask;
        }

        public Task<(int ExitCode, string Output, string Error)> Run(params string[] arguments) =>
            Start(_folder.FullName, [PathOf("out/scan.dll"), .. arguments]);

        /// <summary>
        /// Builds the project that .NET makes from the file, on a machine that has no packages and
        /// can fetch none.
        /// </summary>
        public async Task<(int ExitCode, string Output, string Error)> BuildWithoutPackages()
        {
            var folder = await CopyTo("file", "NuGet.config", NoPackages);
            var convert = await Start(folder, ["project", "convert", "scan.cs", "-o", "project"]);
            Assert.True(convert.ExitCode == 0, convert.Output + convert.Error);
            return await Start(
                Path.Combine(folder, "project"),
                ["build", .. NoServers],
                new() { ["NUGET_PACKAGES"] = PathOf("packages") }
            );
        }

        private string PathOf(string name) => Path.Combine(_folder.FullName, name);

        /// <summary>Copies the scan to a new folder with one other file.</summary>
        private async Task<string> CopyTo(string name, string file, string content)
        {
            var folder = Directory.CreateDirectory(PathOf(name)).FullName;
            var original = Repository.PathOf($"skills/{Skill}/scripts/scan.cs");
            File.Copy(original, Path.Combine(folder, "scan.cs"));
            await File.WriteAllTextAsync(Path.Combine(folder, file), content);
            return folder;
        }

        private static async Task<(int ExitCode, string Output, string Error)> Start(
            string folder,
            string[] arguments,
            Dictionary<string, string>? variables = null
        )
        {
            var start = new ProcessStartInfo("dotnet", arguments)
            {
                WorkingDirectory = folder,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            foreach (var (name, value) in variables ?? [])
            {
                start.Environment[name] = value;
            }
            using var process = Process.Start(start)!;
            var stop = TestContext.Current.CancellationToken;
            var output = process.StandardOutput.ReadToEndAsync(stop);
            var error = process.StandardError.ReadToEndAsync(stop);
            await process.WaitForExitAsync(stop);
            return (process.ExitCode, await output, await error);
        }
    }
}
