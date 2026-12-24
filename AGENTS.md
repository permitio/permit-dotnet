# Working on the .NET SDK

The package ID is `Permit`. Client code uses `PermitSDK` and `PermitSDK.Models`.
Keep client behavior compatible across the target frameworks in `src/permit/PermitSDK.csproj`.
The tests run on each of them (.NET 8, 9, 10 and 11).
Keep `Microsoft.Extensions` packages on the line of the target's own runtime.
The example app lives in `examples/PermitOnboardingApp`.

## Local checks

Follow [Contributing](CONTRIBUTING.md) for tool versions and Git hook installation.
Run these checks at the repository root.

```sh
dotnet tool restore
dotnet restore Permit.sln --locked-mode
dotnet build Permit.sln -c Release --no-restore -warnaserror
dotnet format Permit.sln --verify-no-changes --no-restore
dotnet test --project tests/PermitTests/PermitTests.csproj -c Release --no-build \
  --filter-not-trait 'Category=Integration'
pnpm test
node_modules/.bin/prek run --all-files
```

- Use synthetic data and local HTTP fixtures in `tests/PermitTests`. Never log credentials,
  authorization headers, or user data.
- Integration tests change a real Permit environment. Run them only with explicit approval
  for a disposable environment.
- Regenerate clients with `./generate_openapi.sh`. Use `--refresh` only when updating schemas.
  Keep changes to the generator, schemas and generated clients together.
- Commit lockfiles with dependency changes. Keep the root workflow package private.
  Try notification changes with `dry-run: true` on the step (see [Contributing](CONTRIBUTING.md)).
