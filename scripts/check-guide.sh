#!/usr/bin/env bash
set -euo pipefail

# Compile the examples of the migration guide: "csharp 1.x" against the last 1.x release and
# "csharp 2.0" against the Release build. Then compile tests/MigrationSample against the last 1.x
# release.
# An argument is a folder with a local package of that release, for the time before it is out.
cd "$(dirname "$0")/.."
baseline=1.9.0
work=$PWD/artifacts/guide
new=$PWD/src/permit/bin/Release/net10.0/Permit.dll
guide=MIGRATION.md
calls=docs/generated-clients.md
sample=tests/MigrationSample

# A block in C# that starts in another way would not be compiled.
others=$(grep -nEi '^[[:space:]>]*(`{3,}|~{3,}) *(csharp|cs|c#)([^a-z]|$)' "$guide" |
  grep -vE '^[0-9]+:```csharp (1\.x|2\.0)$' || true)
if [[ -n $others ]]; then
  printf 'These examples need three backticks and "csharp 1.x" or "csharp 2.0":\n%s\n' "$others" >&2
  exit 1
fi

# The tables aren't compiled, so look up each method that they name.
methods=$(jq -r '.methods[] | "\(.service).\(.method)"' api-specs/methods.json | sort -u)
named=$(grep -ohE '(permit\.|`)[A-Z][A-Za-z]+\.[A-Z][A-Za-z]+Async' "$guide" "$calls" |
  sed -E 's/^(permit\.|`)//' | sort -u)
unknown=$(comm -23 <(echo "$named") <(echo "$methods"))
if [[ -n $unknown ]]; then
  printf 'api-specs/methods.json does not have these methods of the guide:\n%s\n' "$unknown" >&2
  exit 1
fi

# The last column has the names of 2.0. Models, properties and options start with a capital.
named=$(awk -F '|' '/^\|/ { print $(NF - 1) }' "$guide" | grep -oE "\`[^\`]+\`" |
  grep -oE '[[:alnum:]_]+' | grep '^[A-Z]' | sort -u)
unknown=$(comm -23 <(echo "$named") <(grep -oE '[[:alnum:]_]+' api/Permit.txt | sort -u))
if [[ -n $unknown ]]; then
  printf 'api/Permit.txt does not have these names in the tables of the guide:\n%s\n' "$unknown" >&2
  exit 1
fi

mkdir -p "$work"
if (($#)); then
  # A cache of its own, so that the local package never stands in for the released one.
  export RestoreAdditionalProjectSources=$1 NUGET_PACKAGES=$work/packages
fi

# Make a new folder, so that no file of an earlier run is left, and print its path.
new_project() {
  local project
  project=$(mktemp -d "$work/$1.XXXXXX")
  # Empty files, so that the ones of the repository don't apply.
  echo '<Project />' >"$project/Directory.Build.props"
  echo '<Project />' >"$project/Directory.Packages.props"
  echo 'root = true' >"$project/.editorconfig"
  echo "$project"
}

build() {
  dotnet build "$1" -warnaserror -maxcpucount:2 -nodeReuse:false
}

compile_examples() {
  local version=$1 nullable=$2 library=$3
  local fence="\`\`\`csharp $version" project started ended
  project=$(new_project "$version")
  cat >"$project/Guide.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>$nullable</Nullable>
    <NoWarn>\$(NoWarn);CS0219;CS1998;CS8321</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    $library
  </ItemGroup>
</Project>
XML
  awk -v fence="$fence" -v folder="$project" -v page="$PWD/$guide" \
    -f scripts/markdown-examples.awk "$guide"
  started=$(grep -Fxc "$fence" "$guide" || true)
  ended=$(find "$project" -maxdepth 1 -name 'Line*.cs' | wc -l)
  if ((ended == 0 || ended != started)); then
    echo "$guide starts $started examples for $version and ends $((ended)) of them." >&2
    exit 1
  fi
  build "$project/Guide.csproj"
  echo "$((ended)) examples for $version compile."
}

compile_sample() {
  local project
  project=$(new_project sample)
  cp -f "$sample"/*.cs "$project"
  cp -f "$sample/Documents.csproj.fixture" "$project/Documents.csproj"
  build "$project/Documents.csproj"
  echo "$sample compiles with $baseline."
}

compile_examples 1.x disable "<PackageReference Include=\"Permit\" Version=\"[$baseline]\" />"
compile_examples 2.0 enable "<Reference Include=\"$new\" />"
compile_sample
