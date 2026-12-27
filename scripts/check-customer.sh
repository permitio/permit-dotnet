#!/usr/bin/env bash
set -euo pipefail

# Build and run tests/CustomerApp against the package, outside of the repository's own settings.
package=${1:?Usage: check-customer.sh path/to/Permit.VERSION.nupkg}
root=$(cd "$(dirname "$0")/.." && pwd)
feed=$(cd "$(dirname "$package")" && pwd)
version=$(basename "$package" .nupkg)
version=${version#Permit.}

# NuGet never replaces a version in its cache, so each package gets a cache of its own.
digest=$(git hash-object "$package")
work=$root/artifacts/customer/$digest
export NUGET_PACKAGES=$work/packages
export PermitVersion=$version

for major in 10 11; do
  project=$work/net$major
  mkdir -p "$project"
  cp -Rf "$root/tests/CustomerApp/CustomerApp.csproj" "$root"/tests/CustomerApp/*.cs \
    "$root/tests/CustomerApp/Calls" "$project"
  # Empty files, so that the ones of the repository don't apply.
  echo '<Project />' >"$project/Directory.Build.props"
  echo '<Project />' >"$project/Directory.Packages.props"
  echo 'root = true' >"$project/.editorconfig"
  # A customer on .NET 10 may have only the .NET 10 SDK, with an older compiler.
  printf '{"sdk": {"version": "%s.0.100", "rollForward": "latestFeature"}}\n' "$major" \
    >"$project/global.json"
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
  cd "$project"
  CustomerFramework=net$major.0 dotnet build -c Release -warnaserror
  dotnet "bin/Release/net$major.0/CustomerApp.dll"
done
