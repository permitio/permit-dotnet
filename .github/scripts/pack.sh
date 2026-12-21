#!/usr/bin/env bash
set -euo pipefail

project=src/permit/PermitSDK.csproj
version=$(dotnet msbuild "$project" -nologo -getProperty:PackageVersion)
output="$RUNNER_TEMP/nuget"
mkdir -p "$output"
dotnet pack "$project" -c Release --no-build -o "$output"
archive="$output/Permit.$version.nupkg"
bash scripts/check-package.sh "$archive" "$version"

# The consumer SBOM covers the union of the SDK target frameworks, without the test tools.
serial=$(node -p 'crypto.randomUUID()')
jq -e --arg version "$version" --arg serial "urn:uuid:$serial" '
  [.dependencies[][] | select(.type != "Project" and .resolved != null)] as $resolved
  | select($resolved | length > 0)
  | {
    bomFormat: "CycloneDX", specVersion: "1.6", serialNumber: $serial, version: 1,
    metadata: { component: { type: "library", name: "Permit", version: $version } },
    components: ([
      .dependencies[] | to_entries[] | select(.value.type != "Project")
      | {type: "library", name: .key, version: .value.resolved,
         purl: "pkg:nuget/\(.key)@\(.value.resolved)"}
    ] | unique_by(.purl))
  }
' src/permit/packages.lock.json >"$output/sbom.json"
(
  cd "$output"
  sha256sum "Permit.$version.nupkg" sbom.json >SHA256SUMS
)
