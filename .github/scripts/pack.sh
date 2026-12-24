#!/usr/bin/env bash
set -euo pipefail

# shellcheck source=.github/scripts/package.sh
source "$(dirname "${BASH_SOURCE[0]}")/package.sh"
version=$(package_version)
output="$RUNNER_TEMP/nuget"
mkdir -p "$output"
dotnet pack "$project" -c Release --no-build "-p:Version=$version" -o "$output"
archive="$output/$package_id.$version.nupkg"
bash scripts/check-package.sh "$archive" "$version"

libraries=$(unzip -Z1 "$archive" | sed -n 's/\.dll$/.pdb/p' | LC_ALL=C sort)
symbols=$(unzip -Z1 "$output/$package_id.$version.snupkg" | sed -n '/\.pdb$/p' | LC_ALL=C sort)
if [[ $symbols != "$libraries" ]]; then
  echo "::error::Expected one symbol file for each library in the package."
  exit 1
fi

# The tests load these copies of the library. The same bytes in the package mean that the whole
# suite ran against what customers get.
frameworks=$(target_frameworks)
for framework in $frameworks; do
  tested=tests/PermitTests/bin/Release/$framework/$package_id.dll
  if ! unzip -p "$archive" "lib/$framework/$package_id.dll" | cmp - "$tested"; then
    echo "::error::The tests on $framework did not run with the library in the package."
    exit 1
  fi
done

# The SBOM lists what a customer gets with the package on any of the target frameworks: the
# dependencies in the package, and what they need in turn. The lockfile gives the versions. It also
# has the tools of the build.
groups=$(unzip -p "$archive" "$package_id.nuspec" |
  yq -p=xml -o=json '.package.metadata.dependencies.group')
serial=$(node -p 'crypto.randomUUID()')
jq -e --arg id "$package_id" --arg version "$version" --arg serial "urn:uuid:$serial" \
  --argjson groups "$groups" '
  .dependencies as $locked
  | def needed($framework):
      . as $name
      | ($locked[$framework][$name] // error("The lockfile has no \($name) for \($framework)."))
      | {type: "library", name: $name, version: .resolved, purl: "pkg:nuget/\($name)@\(.resolved)"},
        ((.dependencies // {}) | keys[] | needed($framework));
  [
    [$groups] | flatten[] | .["+@targetFramework"] as $framework
    | [.dependency // empty] | flatten[] | .["+@id"] | needed($framework)
  ]
  | select(length > 0)
  | {
    bomFormat: "CycloneDX", specVersion: "1.6", serialNumber: $serial, version: 1,
    metadata: { component: { type: "library", name: $id, version: $version } },
    components: unique_by(.purl)
  }
' "$(dirname "$project")/packages.lock.json" >"$output/sbom.json"
(
  cd "$output"
  sha256sum "$package_id.$version.nupkg" "$package_id.$version.snupkg" sbom.json >SHA256SUMS
)
# Later jobs get this digest as a job output and compare the files with it.
digest=$(sha256sum "$output/SHA256SUMS" | cut -d ' ' -f 1)
echo "digest=$digest" >>"$GITHUB_OUTPUT"
