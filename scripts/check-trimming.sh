#!/usr/bin/env bash
set -euo pipefail

# Publish tests/TrimmedApp trimmed and as a native application, and run it. A warning of the
# trimmer or of the native compiler is an error.
cd "$(dirname "$0")/.."
export TrimmedAppFramework TrimmedAppKind

for TrimmedAppFramework in net10.0 net11.0; do
  for TrimmedAppKind in trimmed native; do
    output=artifacts/trimming/$TrimmedAppFramework/$TrimmedAppKind
    dotnet publish tests/TrimmedApp/TrimmedApp.csproj -c Release -o "$output" \
      -maxcpucount:2 -nodeReuse:false
    "$output/TrimmedApp"
  done
done
