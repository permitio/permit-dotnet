#!/usr/bin/env bash
set -euo pipefail

# Compile the examples of the README and of the help texts of the library against the Release build.
# An example is the body of an async method, and "permit" is the client. Each service needs an
# example, in its own text or in that of a method.
cd "$(dirname "$0")/.."
library=$PWD/src/permit/bin/Release/net10.0
work=$PWD/artifacts/examples

members=$(yq -p=xml -o=json '.doc.members.member' "$library/Permit.xml")
examples=$(jq '[
  .[] | select(.example) | {
    member: ."+@name" | sub("^.:"; "") | sub("[(`].*"; ""),
    code: [.example] | flatten | .[] | [.code] | flatten | .[]
  }
]' <<<"$members")

service='capture("^([TM]:)?PermitSDK\\.(?<name>[A-Za-z]+Service)(\\.|$)").name'
services=$(jq -r ".[].\"+@name\" | $service" <<<"$members" | sort -u)
if [[ -z $services ]]; then
  echo "$library/Permit.xml has no help text of a service." >&2
  exit 1
fi
shown=$(jq -r ".[].member | $service" <<<"$examples" | sort -u)
missing=$(comm -23 <(echo "$services") <(echo "$shown"))
if [[ -n $missing ]]; then
  printf 'The help texts of these services have no example:\n%s\n' "$missing" >&2
  exit 1
fi

# A block in C# that starts in another way would not be compiled.
others=$(grep -nEi '^[[:space:]>]*(`{3,}|~{3,}) *(csharp|cs|c#)([^a-z]|$)' README.md |
  grep -vE '^[0-9]+:```csharp$' || true)
if [[ -n $others ]]; then
  printf 'These examples of README.md need a line of only ```csharp:\n%s\n' "$others" >&2
  exit 1
fi

# A new folder, so that no file of an earlier run is left.
mkdir -p "$work"
project=$(mktemp -d "$work/XXXXXX")
# Empty files, so that the ones of the repository don't apply.
echo '<Project />' >"$project/Directory.Build.props"
echo '<Project />' >"$project/Directory.Packages.props"
echo 'root = true' >"$project/.editorconfig"
cat >"$project/Examples.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <DebugType>none</DebugType>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <Using Include="Microsoft.AspNetCore.Builder" />
    <Using Include="Microsoft.AspNetCore.Http" />
    <Using Include="Microsoft.Extensions.DependencyInjection" />
    <Using Include="Microsoft.Extensions.Logging" />
    <Using Include="PermitSDK" />
    <Using Include="PermitSDK.Api" />
    <Reference Include="$library/Permit.dll" />
  </ItemGroup>
</Project>
XML
# An error names the member with the example, and the line in the example.
jq -r 'to_entries[] | "internal static class Example\(.key)
{
    internal static async Task Run(Permit permit)
    {
#line 1 \"\(.value.member)\"
\(.value.code)
#line default
    }
}"' <<<"$examples" >"$project/Examples.cs"
awk -v fence='```csharp' -v folder="$project" -v page="$PWD/README.md" \
  -f scripts/markdown-examples.awk README.md
shopt -s nullglob
readme=("$project"/Line*.cs)
started=$(grep -Fxc '```csharp' README.md || true)
if ((${#readme[@]} == 0 || ${#readme[@]} != started)); then
  echo "README.md starts $started examples and ends ${#readme[@]} of them." >&2
  exit 1
fi
dotnet build "$project/Examples.csproj" -warnaserror -maxcpucount:2 -nodeReuse:false
count=$(jq length <<<"$examples")
echo "$count examples of the help texts compile, and ${#readme[@]} of the README."
