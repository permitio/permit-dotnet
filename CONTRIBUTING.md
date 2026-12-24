# Contributing to the .NET SDK

Use the .NET SDK pinned in [global.json](global.json) alongside .NET SDKs 8.0.428, 9.0.321
and 10.0.405, which bring the older runtimes. The library targets .NET 8, 9, 10 and 11, and
the tests run on all four. Run commands from the repository root.

## Build and test locally

```sh
dotnet tool restore
dotnet restore Permit.sln --locked-mode
dotnet build Permit.sln -c Release --no-restore -warnaserror
dotnet format Permit.sln --verify-no-changes --no-restore
dotnet test --project tests/PermitTests/PermitTests.csproj -c Release --no-build \
  --filter-not-trait 'Category=Integration'
dotnet package list --project Permit.sln --vulnerable --include-transitive \
  --no-restore --format json
```

The default tests use a local HTTP server. They require no credentials or Permit account.
To apply formatting, run `dotnet format Permit.sln --no-restore`. If you update a dependency,
run `dotnet restore Permit.sln --force-evaluate` and commit the reviewed `packages.lock.json`
files alongside the project changes.

Each target framework takes `Microsoft.Extensions` packages from its own runtime's line, at the
newest patch. For example, `net8.0` stays on 8.0.x. A higher major would stop applications that
pin their runtime's line from restoring, and `scripts/check-package.sh` rejects it.

### Optional integration tests

These tests **create, update and delete data** in a real Permit environment. Use an isolated,
disposable environment with its own PDP. Set `PERMIT_API_KEY` from a secret manager and set
`PDP_URL` if your PDP runs somewhere other than `http://localhost:7766`.
Run on one target at a time to avoid collisions.

```sh
dotnet test --project tests/PermitTests/PermitTests.csproj -f net10.0 \
  --explicit only --filter-trait 'Category=Integration'
```

## Regenerate API clients

The client definitions come from `openapi.json` and `pdp-openapi.json`. After `dotnet tool restore`,
run the generation script with Bash. The default uses the checked-in schemas.

```sh
./generate_openapi.sh
git diff -- src/permit/PermitOpenAPI.cs src/permit/PermitPDPOpenAPI.cs
```

To update the schemas intentionally, install `curl` and `jq` and run
`./generate_openapi.sh --refresh`. Review the schema changes and generated C# together.
Change the NSwag configuration or transformation scripts for generation fixes. Keep
handwritten behavior in the SDK classes.

Preserve the two local PDP role removal request bodies when refreshing schemas. The
[local facts API][facts] forwards these requests to the management API. The PDP schema
references the existing `RoleAssignmentRemove` and `UserRoleRemove` models in `openapi.json`.
The NSwag configuration reuses the generated SDK models. Check that regeneration still
requires both bodies and accepts HTTP 204.

Keep nullable query parameters and invite fields typed when updating the [cloud schema][api].
The client snapshot represents nullable scalar unions with `nullable: true` so NSwag keeps
the original CLR types. Optional invite and decision log fields stay out of requests when unset.

[api]: https://api.permit.io/v2/openapi.json
[facts]: https://docs.permit.io/how-to/manage-data/local-facts-uploader/

## Workflow tools and Git hooks

The private [package.json](package.json) at the repository root pins Node.js and pnpm
for the hooks and workflow scripts in `.github/scripts`. Keep the manifest and lockfile
at the root so Dependabot can update them. Match `@types/node` to the Node.js major version.
The notification tests also use Bash and `jq`. Run the hook commands from the repository root.

```sh
pnpm audit --audit-level=low
pnpm install --frozen-lockfile --ignore-scripts
node_modules/.bin/prek install
node_modules/.bin/prek run --all-files
pnpm test
```

The hooks check formatting, lint, types, lockfile consistency, workflows, shell scripts,
spelling and secrets. The weekly scan checks NuGet and pnpm dependencies, Git history and the
Dependabot queue. Run `node .github/scripts/slack-previews.ts` to render notification examples
locally. The previews use synthetic data and a mock webhook and stay in the ignored
`.github/scripts/slack-previews/` directory.

## Pull requests

Open a pull request against `main` with the behavior change, tests and any compatibility
considerations. Add or update tests and examples for public API changes. CI runs the offline
tests on all four runtimes. On .NET 10 and 11 it also requires at least 70% coverage of changed
executable lines in handwritten SDK code. Use the [security policy](SECURITY.md) for
vulnerability reports.

## Publishing to NuGet

Merging to `main` runs checks. A published GitHub release triggers
[the publishing workflow](.github/workflows/dotnet-sdk-publish.yml).

Before publishing, the package owner must configure a NuGet trusted publishing policy for
`permitio/permit-dotnet`, workflow `dotnet-sdk-publish.yml` and environment `release`.
Set the GitHub Actions variable `NUGET_USER` to the associated NuGet username. The publish
job uses GitHub OIDC to obtain a short-lived credential.

A release tag must reference a commit on `main` and match `PackageVersion` in
`src/permit/PermitSDK.csproj` (`VersionPrefix` and any `VersionSuffix`). Use a numeric
version such as `1.2.3` or mark a tag such as `1.2.3-rc.1` as a prerelease. Keep the
[changelog](CHANGELOG.md) aligned with published versions.

The workflow builds and tests the SDK, attests the package, publishes it and verifies
the NuGet signature and package contents. If publishing or verification fails, check
[the registry](https://www.nuget.org/packages/Permit) before retrying.
