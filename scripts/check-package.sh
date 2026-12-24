#!/usr/bin/env bash
set -euo pipefail

archive=${1:?Pass the path to a Permit NuGet package}
version=${2:?Pass the expected package version}
# shellcheck source=.github/scripts/package.sh
source "$(dirname "${BASH_SOURCE[0]}")/../.github/scripts/package.sh"
frameworks=$(target_frameworks)
entries=$(unzip -Z1 "$archive")
manifest=$(unzip -p "$archive" "$package_id.nuspec")

for field in "<id>$package_id</id>" "<version>$version</version>" \
  '<readme>README.md</readme>' '<license type="expression">Apache-2.0</license>' \
  '<projectUrl>https://docs.permit.io/sdk/dotnet/quickstart-dotnet</projectUrl>' \
  '<repository type="git" url="https://github.com/permitio/permit-dotnet"'; do
  if ! grep -Fq "$field" <<<"$manifest"; then
    echo "$archive is missing expected package metadata $field" >&2
    exit 1
  fi
done

# An application that pins its own runtime's line of these packages can't restore a higher major.
count=$(wc -l <<<"$frameworks")
if ! yq -p=xml -o=json '.package.metadata.dependencies.group' <<<"$manifest" |
  jq -e --argjson count "$count" '[.] | flatten | length == $count and all(.[];
    (.["+@targetFramework"] | capture("^net(?<major>[0-9]+)\\.0$").major) as $major
    | [.dependency[] | select(.["+@id"] | startswith("Microsoft.Extensions."))]
    | length > 0 and all(.[]; .["+@version"] | startswith("\($major).")))' >/dev/null; then
  echo "$archive needs Microsoft.Extensions packages from another runtime's line" >&2
  exit 1
fi

# The help texts in the .xml files appear in the customer's editor.
required=$(
  echo README.md
  while IFS= read -r framework; do
    printf '%s\n' "lib/$framework/$package_id.dll" "lib/$framework/$package_id.xml"
  done <<<"$frameworks"
)
while IFS= read -r entry; do
  if ! grep -Fxq "$entry" <<<"$entries" ||
    [[ $(unzip -p "$archive" "$entry" | wc -c) -eq 0 ]]; then
    echo "$archive is missing a nonempty $entry" >&2
    exit 1
  fi
done <<<"$required"

while IFS= read -r entry; do
  case "$entry" in
  "$package_id.nuspec" | _rels/.rels | '[Content_Types].xml' | .signature.p7s) ;;
  package/services/metadata/core-properties/*.psmdcp) ;;
  *)
    if ! grep -Fxq "$entry" <<<"$required"; then
      echo "Unexpected file in $archive ($entry)" >&2
      exit 1
    fi
    ;;
  esac
done <<<"$entries"
