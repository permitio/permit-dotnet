#!/usr/bin/env bash
set -euo pipefail

archive=${1:?Pass the path to a Permit NuGet package}
version=${2:?Pass the expected package version}
entries=$(unzip -Z1 "$archive")
manifest=$(unzip -p "$archive" Permit.nuspec)

for field in '<id>Permit</id>' "<version>$version</version>" \
  '<readme>README.md</readme>' '<license type="expression">Apache-2.0</license>' \
  '<projectUrl>https://docs.permit.io/sdk/dotnet/quickstart-dotnet</projectUrl>' \
  '<repository type="git" url="https://github.com/permitio/permit-dotnet"'; do
  if ! grep -Fq "$field" <<<"$manifest"; then
    echo "$archive is missing expected package metadata $field" >&2
    exit 1
  fi
done

for entry in README.md lib/net{8,9,10,11}.0/Permit.dll; do
  if ! grep -Fxq "$entry" <<<"$entries" || [[ $(unzip -p "$archive" "$entry" | wc -c) -eq 0 ]]; then
    echo "$archive is missing a nonempty $entry" >&2
    exit 1
  fi
done

# An application that pins its own runtime's line of these packages can't restore a higher major.
if ! yq -p=xml -o=json '.package.metadata.dependencies.group' <<<"$manifest" |
  jq -e 'length == 4 and all(.[];
    (.["+@targetFramework"] | capture("^net(?<major>[0-9]+)\\.0$").major) as $major
    | [.dependency[] | select(.["+@id"] | startswith("Microsoft.Extensions."))]
    | length > 0 and all(.[]; .["+@version"] | startswith("\($major).")))' >/dev/null; then
  echo "$archive needs Microsoft.Extensions packages from another runtime's line" >&2
  exit 1
fi

while IFS= read -r entry; do
  case "$entry" in
  Permit.nuspec | README.md | _rels/.rels | '[Content_Types].xml' | .signature.p7s) ;;
  package/services/metadata/core-properties/*.psmdcp) ;;
  lib/net8.0/Permit.dll | lib/net9.0/Permit.dll) ;;
  lib/net10.0/Permit.dll | lib/net11.0/Permit.dll) ;;
  *)
    echo "Unexpected file in $archive ($entry)" >&2
    exit 1
    ;;
  esac
done <<<"$entries"
