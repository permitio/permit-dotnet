# Working on the .NET SDK

The package ID is `Permit`, the namespace `PermitSDK` and the client class `Permit`.
The library runs on .NET 10 and 11 and must behave the same on both.

- `src/permit` is the library. `BannedSymbols.txt` lists the calls that it must not use.
- `src/permit/**/*.g.cs` is generated from `api-specs`. Never edit it. Change the files there and
  run the generator, see [its README](api-specs/README.md).
- `tests/PermitTests` runs on both runtimes, against local HTTP servers. Its `rules.json` lists how
  the library behaves, with the tests that prove each rule. Rename a test there too.
- `tests/PermitLiveTests` has the scenarios that CI runs against Permit. A public method needs
  a scenario or a line in `local-only.txt`. Never run them without being asked.
- `tests/CustomerApp` is a customer's project. It uses the package, calls each public method and
  isn't in `Permit.sln`.
- `api/Permit.txt` is the public API, and `api/Behaviour.txt` what each method does when a server
  fails. `api/breaks.txt` lists the breaks since 1.x.
- `MIGRATION.md` tells users of 1.x what to change. A break without a compile error goes first,
  and needs lines in [tests/MigrationSample](tests/MigrationSample/README.md), a project for 1.9.0.
- `skills/permit-dotnet-2-migration` applies that guide for a customer. The package contains it.
- `docs/adding-operations.md` shows how to write a service and its tests.
- `README.md` is also the page of the package on nuget.org, so its links are whole addresses.
- `examples/PermitOnboardingApp` is a small web application. The docs link to it.
- `docs/reference` configures the reference site, which shows the help texts of the library.

## Local checks

Follow [Contributing](CONTRIBUTING.md) for tool versions and Git hook installation.
Run these checks at the repository root.

```sh
dotnet tool restore
dotnet restore Permit.sln --locked-mode
dotnet build Permit.sln -c Release --no-restore -warnaserror
dotnet test --project tests/PermitTests/PermitTests.csproj -c Release --no-build
bash scripts/check-api-breaks.sh
bash scripts/check-guide.sh
bash scripts/check-examples.sh
bash scripts/build-reference.sh artifacts/reference
dotnet pack src/permit/PermitSDK.csproj -c Release --no-build -o artifacts/package
bash scripts/check-package.sh artifacts/package/Permit.2.0.0.nupkg 2.0.0
bash scripts/check-customer.sh artifacts/package/Permit.2.0.0.nupkg
bash scripts/check-trimming.sh
pnpm test
git add --all
node_modules/.bin/prek run --all-files
```

- Format with `dotnet csharpier format .`. The build checks the code style.
- For a change of the public API, run the tests with `UPDATE_API=1` and review the diff of
  `api/Permit.txt` and `api/Behaviour.txt`. A new `required` property breaks customers.
- Run all tests, and not a filter, before a commit. `CompletenessTests` needs what they sent.
- Name an entry of the migration guide in `api/breaks.txt` for each break since 1.x. Never
  renumber an entry.
- If the library needs a banned call, disable `RS0030` for that line and give the reason.
- Tests run with a Persian culture and in the time zone of New York. Format numbers and dates with
  the invariant culture, and never use the time zone of the machine.
- Use synthetic data and local HTTP servers in tests. Never log credentials, authorization
  headers or user data.
- Package versions live in `Directory.Packages.props`. Commit lockfiles with dependency changes.
  The library may depend only on the logging abstractions, and only on .NET 10.
- Keep the root workflow package private. Try notification changes with `dry-run: true` on the
  step (see [Contributing](CONTRIBUTING.md)).
