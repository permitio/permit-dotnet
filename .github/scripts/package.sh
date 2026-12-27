# shellcheck shell=bash
# Source this file for the names of the package and its .NET versions.

# shellcheck disable=SC2034  # The scripts that source this file use the name.
package_id=Permit
project=src/permit/PermitSDK.csproj

# Prints the version in the project file, or the one that a release or rehearsal has set.
package_version() {
  if [[ -n ${RELEASE_VERSION:-} ]]; then
    echo "$RELEASE_VERSION"
  else
    # On Windows, dotnet ends its lines with CRLF.
    dotnet msbuild "$project" -nologo -getProperty:PackageVersion | tr -d '\r'
  fi
}

# Prints one target framework on each line, such as net10.0.
target_frameworks() {
  local list
  list=$(dotnet msbuild "$project" -nologo -getProperty:TargetFrameworks | tr -d '\r')
  if [[ $list != net* ]]; then
    echo "::error::$project names no target frameworks." >&2
    return 1
  fi
  tr ';' '\n' <<<"$list"
}
