# Contributing to the .NET SDK

Use the .NET SDK pinned in [global.json](global.json) alongside .NET SDK 10.0.405.
The library and its tests run on .NET 10 and 11. Run commands from the repository root.

## Build and test locally

```sh
dotnet tool restore
dotnet restore Permit.sln --locked-mode
dotnet build Permit.sln -c Release --no-restore -warnaserror
dotnet csharpier check .
dotnet test --project tests/PermitTests/PermitTests.csproj -c Release --no-build
dotnet package list --project Permit.sln --vulnerable --include-transitive \
  --no-restore --format json
```

The tests use local HTTP servers. They require no credentials or Permit account.
To apply formatting, run `dotnet csharpier format .`. The versions of all packages are in
[Directory.Packages.props](Directory.Packages.props). If you update a dependency, run
`dotnet restore Permit.sln --force-evaluate` and commit the reviewed `packages.lock.json`
files alongside the version change. Do the same when Dependabot raises the .NET SDK in
`global.json`, because it sets the version of a build package. Raise the .NET 10 SDK by hand, in
each workflow and at the top of this page: a test fails if they differ.

The build fails for calls that [BannedSymbols.txt](src/permit/BannedSymbols.txt) lists. Each
line there says what to use instead.

## Test the tests

Each final release starts [a workflow](.github/workflows/mutation.yml) that plants small mistakes
in the library with [Stryker.NET][stryker], one at a time, and runs the tests that reach it. It
fails if they find too few of them, and its report lists the others. No release waits for it, and
Slack gets a message if it fails. Run it for one file like this:

```sh
cd tests/PermitTests
dotnet stryker --mutate "**/Internal/Pages.cs"
```

Most of the time goes into finding out which test reaches which line, so a file takes at least ten
minutes. Do not run all files on your computer: that takes hours.
[stryker-config.json](tests/PermitTests/stryker-config.json) allows one worker, because more of them
[report mistakes that a test finds as not found][workers]. It also leaves out two tests that always
fail there: Stryker.NET adds types to the public API, and does not run all tests for each mistake.
The planted mistakes make the library much slower, so it leaves out the tests of speed too. Put such
a test into `SpeedTests`, which run when no other test does, and end its name with
`_in_a_short_time`.

[stryker]: https://stryker-mutator.io/docs/stryker-net/introduction/
[workers]: https://github.com/stryker-mutator/stryker-net/issues/3832

## Change what the SDK covers

The folder `api-specs` holds the pinned API specs and the SDK's decision for each operation, method
and model. The files `src/permit/**/*.g.cs` are generated from it. Never edit them. The
[README](api-specs/README.md) of that folder has the commands and the rules. CI runs these checks:

```sh
dotnet run --project tools/ApiSpecs -- check
dotnet run --project tools/ApiSpecs -- check-models
```

[Add an API operation](docs/adding-operations.md) shows how to write the method for an operation,
and its test.

## Change the public API

[api/Permit.txt](api/Permit.txt) shows the public API. [api/Behaviour.txt](api/Behaviour.txt) shows
what each method does when a server refuses or fails, such as when it sends its request again. Tests
compare the library with both. To change one, write the files again and review the diff.

```sh
UPDATE_API=1 dotnet test --project tests/PermitTests/PermitTests.csproj -c Release --no-build
```

`dotnet pack` compares the public API with the release that `PackageValidationBaselineVersion` in
[PermitSDK.csproj](src/permit/PermitSDK.csproj) names. It fails if a member is gone or a parameter
has another name.

[tests/CustomerApp](tests/CustomerApp) is the project of a customer. CI builds and runs it with
the finished package on both runtimes. It must create each type that a customer can create, and call
each public method. So a new `required` property or another order of arguments, which breaks
customers, also breaks this project. The application fails and names the methods that it doesn't
call.

[tests/TrimmedApp](tests/TrimmedApp) makes one call of each service against a local server.
`check-trimming.sh` publishes it trimmed and with Native AOT for both runtimes, and runs it. The
check fails for a warning, for a wrong request or value, and for a service without a call. It needs
a C compiler, see [the prerequisites of Native AOT][aot].

[api/breaks.txt](api/breaks.txt) lists the breaks since the last 1.x release, each with its entry
in the migration guide. CI fails for a break without a line and for a line without a break.

Each entry of [MIGRATION.md](MIGRATION.md) keeps its ID and its heading, because links point to
them. `check-guide.sh` compiles the examples: those marked `csharp 1.x` with version 1.9.0, and
those marked `csharp 2.0` with the Release build.

A change that the compiler does not find also needs texts to search for, and lines in
[tests/MigrationSample](tests/MigrationSample/README.md), an application for version 1.9.0. A test
fails without them, and `check-guide.sh` compiles the application.

[skills/permit-dotnet-2-migration](skills/permit-dotnet-2-migration/SKILL.md) tells the coding
agent of a customer how to apply the guide. Its scan reads the texts from the guide. The package
contains the skill, the guide and the files that the guide links to.

These commands need Bash, `jq`, `unzip` and [yq](https://github.com/mikefarah/yq).

```sh
bash scripts/check-api-breaks.sh
bash scripts/check-guide.sh
dotnet pack src/permit/PermitSDK.csproj -c Release --no-build -o artifacts/package
bash scripts/check-package.sh artifacts/package/Permit.2.0.0.nupkg 2.0.0
bash scripts/check-customer.sh artifacts/package/Permit.2.0.0.nupkg
bash scripts/check-trimming.sh
```

[aot]: https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/#prerequisites

## Build the reference

The site at <https://permitio.github.io/permit-dotnet/> shows the help texts of the library, the
README, the changelog and the migration guide. Each page has a Markdown copy, and `llms.txt` lists
them. [docs/reference](docs/reference) holds the configuration of DocFX. The commands need `jq` and
`yq`, and read the Release build.

```sh
bash scripts/check-examples.sh
bash scripts/build-reference.sh artifacts/reference
python3 -m http.server --directory artifacts/reference/site
```

`check-examples.sh` compiles the examples of the README and of the help texts. An example is the
body of an async method, and `permit` is the client. Each service needs one in its help texts.
`build-reference.sh` fails for a public member, a parameter or a result without a text, and for a
broken link. It needs a new folder.

CI runs both. The site changes only with a final release, after
[dotnet-sdk-publish.yml](.github/workflows/dotnet-sdk-publish.yml) has verified the package. To
repeat a failed deployment, run [reference.yml](.github/workflows/reference.yml) for the tag of the
latest release.

## Live tests

The classes `*Scenarios` in [tests/PermitLiveTests](tests/PermitLiveTests) call Permit the way an
application does. The build compiles them with the source of the SDK, and CI runs them with the
package that the build job packed. Each job creates an environment of its own, and deletes it at
the end, also after a failure:

| Job           | PDP                                          | If it fails     |
| ------------- | -------------------------------------------- | --------------- |
| `live`        | The image that `api-specs/sources.json` pins | `CI` fails      |
| `live-newest` | `permitio/pdp-v2:latest`                     | `CI` only warns |
| `live-cloud`  | The cloud PDP                                | `CI` only warns |

A job also fails if a scenario class did not run, if a scenario was skipped, or if there is no
scenario at all. The job with the cloud PDP leaves out the classes with `ContainerPdp` in their
name, and the others leave out those with `CloudPdp`.

### Add a scenario

`LiveCoverageTests` fails for a public method that sends a request and that no scenario calls. Add
the call to a class `*Scenarios`:

- All scenarios of a run share one environment, so use keys that no other scenario has. Nothing
  needs to be deleted at the end. Start the key of a new environment with that of the scratch
  environment and a dash, so that CI deletes it too.
- A PDP gets new data after a while. Use `WaitForAsync` for a decision that only this data allows,
  before you check a denial.
- Never print an API key, a token or a whole reply that holds one.

If CI cannot call the method, add a line to
[local-only.txt](tests/PermitLiveTests/local-only.txt). Its header explains the reasons.

### Run them against Permit

You need Docker, Node.js and a project-level API key that can create environments. Never use a
project that holds real data. The file that `GITHUB_ENV` names holds the API key of the new
environment, so delete it afterwards.

```sh
export PERMIT_LIVE_API_URL=https://api.permit.io PERMIT_LIVE_PDP_URL=http://127.0.0.1:7766
export PERMIT_LIVE_PROJECT_KEY=...
export GITHUB_RUN_ID=<a number of your own> GITHUB_RUN_ATTEMPT=1 GITHUB_ENV="$(mktemp)"
export GITHUB_STEP_SUMMARY=/dev/null
node .github/scripts/scratch-env.ts create local
set -a && . "$GITHUB_ENV" && set +a
PDP_IMAGE=permitio/pdp-v2:<tag> bash .github/scripts/pdp.sh up
bash scripts/live-tests.sh artifacts/package/Permit.2.0.0.nupkg
bash .github/scripts/pdp.sh down
node .github/scripts/scratch-env.ts delete
```

### Pull requests from forks and Dependabot

Their runs get no secrets, so the live tests are skipped and `CI` fails. Nothing merges without
them:

- For a fork, a maintainer reviews the commits, moves them to a branch of this repository and opens
  a pull request from it.
- For Dependabot, a maintainer reviews the update and pushes a commit to its branch. An empty one
  is enough.

### Leftover scratch environments

The key of an environment is `dotnetsdk-ci-<run>-<attempt>-<leg>`. Once a day,
`scratch-env-sweep.yml` deletes those older than 6 hours and posts the result to Slack. The job
summary names them.

- **Found, none deleted:** deletes are off. The delete step of the run in the key says why the
  environment stayed.
- **Not all deleted:** the summary says what the API answered. Run the workflow again, or delete
  the environments by hand.
- **Did not complete:** the result is unknown. Read the log and run the workflow again.

### Settings in GitHub

The live tests need these settings:

- Two organization secrets are shared with this repository. Do not set them in the repository
  itself, where they would replace those of the organization.
  - `PERMITIO_SDK_CI_PROJECT_API_KEY`, a project-level API key of the CI project. It can create,
    read and delete environments and read their API keys.
  - `PERMITIO_RND_SLACK_WEBHOOK_URL`, for the result of the sweep.
- Merges into `main` require the check `CI`, and no other job of the workflow.
- The workflow runs of all outside contributors require approval.

Other repositories use the same CI project, so the sweep touches only environments whose key has the
form above. It deletes them because an administrator set this variable. Without it, the sweep only
lists them:

```sh
gh variable set SCRATCH_ENV_SWEEP --body delete -R permitio/permit-dotnet
```

To turn them off, run `gh variable delete SCRATCH_ENV_SWEEP -R permitio/permit-dotnet`.

## Workflow tools and Git hooks

The private [package.json](package.json) at the repository root pins Node.js and pnpm
for the hooks and workflow scripts in `.github/scripts`. Keep the manifest and lockfile
at the root so Dependabot can update them. Match `@types/node` to the Node.js major version.
The notification tests also use Bash and `jq`. Run the hook commands from the repository root.

```sh
pnpm audit --audit-level=low
pnpm install --frozen-lockfile --ignore-scripts
node_modules/.bin/prek install
git add --all
node_modules/.bin/prek run --all-files
pnpm test
```

The hooks check formatting, lint, types, lockfile consistency, workflows, shell scripts,
spelling and secrets. Stage your changes first. The secret check reads only staged changes, and
the checks of workflows, shell scripts and spelling skip a new file that Git does not know.

CI also runs zizmor and Gitleaks on their own, and a test fails if a hook has another version. When
Dependabot raises the hook, raise zizmor in [tests.yml](.github/workflows/tests.yml), or Gitleaks
and its digest in [install-gitleaks.sh](.github/scripts/install-gitleaks.sh).

The weekly scan checks NuGet and pnpm dependencies, Git history and the Dependabot queue.

The workflows post to Slack with the shared action `slack-notify` of
[permitio/actions](https://github.com/permitio/actions). The `config` of the step says what the
message reports. The one of the weekly scan also names each project of `Permit.sln`, so add a new
project there. With `dry-run: true` the action posts nothing and has the message in its output
`payload`. Never print the payload of the weekly scan, because the logs of this repository are
public.

## Pull requests

Open a pull request against `main` with the behavior change, tests and any compatibility
considerations. Add or update tests and examples for public API changes. CI tests both
runtimes on Linux, macOS and Windows, and installs the package on each of them. It requires at
least 70% coverage of changed executable lines in handwritten SDK code. Use the
[security policy](SECURITY.md) for vulnerability reports.

## Publishing to NuGet

Merging to `main` runs checks and publishes nothing. A published GitHub release starts the release
workflow, and a person approves it. [Publishing the .NET SDK](PUBLISHING.md) describes how to
prepare, rehearse, release and rerun, and what to check afterwards.
