#!/usr/bin/env bash
set -euo pipefail

# Build tests/PermitLiveTests with a package in place of the source, and run it. The options go to
# the test runner. With --list-tests it calls nothing and needs no environment.
package=${1:?Usage: live-tests.sh path/to/Permit.VERSION.nupkg [OPTIONS OF THE TEST RUNNER]}
shift
root=$(cd "$(dirname "$0")/.." && pwd)
feed=$(cd "$(dirname "$package")" && pwd)
version=$(basename "$package" .nupkg)
version=${version#Permit.}

# The lock file stays behind, because it is for the build with the source.
sources=("$root"/tests/PermitLiveTests/{*.cs,PermitLiveTests.csproj,xunit.runner.json})
digest=$(git hash-object "$package" "${sources[@]}" | git hash-object --stdin)
project=$root/artifacts/live/$digest/project
# NuGet never replaces a version in its cache, so each package gets a cache of its own.
export NUGET_PACKAGES=$root/artifacts/live/$digest/packages
mkdir -p "$project"
cp -f "${sources[@]}" "$project"
cat >"$project/nuget.config" <<XML
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Permit" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML
# The build of Permit.sln checks the code style.
PermitVersion=$version dotnet build "$project/PermitLiveTests.csproj" -c Release -warnaserror \
  -p:RunAnalyzers=false -p:GenerateDocumentationFile=false
output=$project/bin/Release/net10.0
packed=$(unzip -p "$package" lib/net10.0/Permit.dll | git hash-object --stdin)
if [[ $(git hash-object "$output/Permit.dll") != "$packed" ]]; then
  echo "::error::The scenarios were not built with the Permit.dll of $package." >&2
  exit 1
fi
echo "The scenarios use the Permit.dll of the package, $packed."
dotnet "$output/PermitLiveTests.dll" "$@"
