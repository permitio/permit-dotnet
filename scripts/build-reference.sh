#!/usr/bin/env bash
set -euo pipefail

# Build the reference site from the Release build, with a Markdown copy of each page and an
# llms.txt. The argument is a new folder, and the site is in its folder "site". It fails for a
# public member without a text and for a broken link.
if [[ -e $1 ]]; then
  echo "$1 exists. Name a new folder, so that no page of an earlier build is left." >&2
  exit 1
fi
mkdir -p "$1"
out=$(cd "$1" && pwd)
cd "$(dirname "$0")/.."
source=$out/source
site=$out/site
url=https://permitio.github.io/permit-dotnet
quickstart=https://docs.permit.io/sdk/dotnet/quickstart-dotnet/

# DocFX reads only files below the folder of its configuration.
mkdir -p "$source/library" "$source/docs"
cp -R docs/reference/* MIGRATION.md CHANGELOG.md skills "$source"
cp README.md "$source/index.md"
cp docs/generated-clients.md "$source/docs"
cp src/permit/bin/Release/net11.0/Permit.{dll,pdb,xml} "$source/library"

dotnet docfx metadata "$source/docfx.json" --warningsAsErrors

# ToString says in its summary what it returns. A call without a result has nothing to describe.
missing=$(yq -o=json -I=0 '.items' "$source"/api/PermitSDK*.yml | jq -r '
  def blank: (. // "") | test("^\\s*$");
  .[] | select(.type != "Namespace") | .uid as $uid
  | (select(.summary | blank) | $uid),
    (.syntax // {} | (.parameters, .typeParameters)[]? | select(.description | blank)
      | "\($uid): \(.id)"),
    (select(.type == "Method" or .type == "Operator") | select(.name | test("^ToString") | not)
      | .syntax.return // empty
      | select(.type != "System.Threading.Tasks.Task" and (.description | blank))
      | "\($uid): the result")')
if [[ -n $missing ]]; then
  printf 'These public members, parameters and results have no help text:\n%s\n' "$missing" >&2
  exit 1
fi

dotnet docfx build "$source/docfx.json" --warningsAsErrors

dotnet docfx metadata "$source/docfx.json" --warningsAsErrors --outputFormat markdown \
  --output "$out/markdown"
cp "$source"/{index,MIGRATION,CHANGELOG}.md "$site"
cp "$source/docs/generated-clients.md" "$site/docs"
for page in "$out"/markdown/*.md; do
  name=$(basename "$page")
  tr -d '\r' <"$page" | sed -E -f docs/reference/markdown.sed | cat -s >"$site/api/$name"
done

# List the types of a namespace, each with the first sentence of its text.
types() {
  awk -v url="$url/api" '
    /^ \[[^]]+\]\([^)]+\.md\)$/ { split($0, link, /[][()]+/); text = ""; next }
    link[2] && /^#/ { link[2] = "" }
    link[2] && NF { text = text (text ? " " : "") $0; next }
    link[2] && text {
      sub(/\. .*/, ".", text)
      printf "- [%s](%s/%s): %s\n", link[2], url, link[3], text
      link[2] = ""
    }
  ' "$site/api/$1.md"
}
{
  cat <<TEXT
# Permit .NET SDK

> The .NET client for Permit.io, which decides what users may do in an application. The NuGet
> package is \`Permit\`, the namespace is \`PermitSDK\`, and the client class is \`Permit\`.

- [Install the package and make a first check]($url/index.md)
- [Upgrade from 1.x]($url/MIGRATION.md)
- [Skill that upgrades an application from 1.x]($url/skills/permit-dotnet-2-migration/SKILL.md)
- [Changes of each version]($url/CHANGELOG.md)
- [Quickstart, with the setup of Permit.io]($quickstart)

## Client, services, options and errors

TEXT
  types PermitSDK
  printf '\n## Models that the services take and return\n\n'
  types PermitSDK.Api
} >"$site/llms.txt"
unlisted=$(comm -3 <(cd "$site/api" && printf '%s\n' PermitSDK.*.md | grep -vx PermitSDK.Api.md |
  sort) <(grep -oE 'PermitSDK\.[^)]+\.md' "$site/llms.txt" | sort))
if [[ -n $unlisted ]]; then
  printf 'llms.txt does not list exactly the pages of the types:\n%s\n' "$unlisted" >&2
  exit 1
fi

echo "The site is in $site."
