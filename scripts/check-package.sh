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

# The logging abstractions of .NET 10's own line are the only dependency. .NET 11 contains them.
if ! yq -p=xml -o=json '.package.metadata.dependencies.group' <<<"$manifest" |
  jq -e 'length == 2
    and .[0]["+@targetFramework"] == "net10.0"
    and ([.[0].dependency] | flatten | length == 1)
    and .[0].dependency["+@id"] == "Microsoft.Extensions.Logging.Abstractions"
    and (.[0].dependency["+@version"] | startswith("10."))
    and .[1]["+@targetFramework"] == "net11.0"
    and .[1].dependency == null' >/dev/null; then
  echo "$archive has other dependencies than expected" >&2
  exit 1
fi

for entry in README.md lib/net{10,11}.0/Permit.{dll,xml}; do
  if ! grep -Fxq "$entry" <<<"$entries" || [[ $(unzip -p "$archive" "$entry" | wc -c) -eq 0 ]]; then
    echo "$archive is missing a nonempty $entry" >&2
    exit 1
  fi
done

# The skill for the upgrade, with the guide and the files that the guide links to.
skill=skills/permit-dotnet-2-migration
for entry in "$skill"/{SKILL.md,scripts/scan.cs} \
  "$skill"/references/{MIGRATION,CHANGELOG,docs/generated-clients}.md; do
  file=${entry#"$skill/references/"}
  if ! unzip -p "$archive" "$entry" | cmp - "$file"; then
    echo "$archive needs $file as $entry" >&2
    exit 1
  fi
done

while IFS= read -r entry; do
  case "$entry" in
  Permit.nuspec | README.md | _rels/.rels | '[Content_Types].xml' | .signature.p7s) ;;
  package/services/metadata/core-properties/*.psmdcp) ;;
  lib/net10.0/Permit.dll | lib/net10.0/Permit.xml) ;;
  lib/net11.0/Permit.dll | lib/net11.0/Permit.xml) ;;
  "$skill"/SKILL.md | "$skill"/scripts/scan.cs) ;;
  "$skill"/references/MIGRATION.md | "$skill"/references/CHANGELOG.md) ;;
  "$skill"/references/docs/generated-clients.md) ;;
  *)
    echo "Unexpected file in $archive ($entry)" >&2
    exit 1
    ;;
  esac
done <<<"$entries"
