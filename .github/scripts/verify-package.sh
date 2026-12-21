#!/usr/bin/env bash
set -euo pipefail

cd "$RUNNER_TEMP/nuget"
sha256sum --check SHA256SUMS
archive="Permit.$RELEASE_TAG.nupkg"
gh attestation verify "$archive" --repo "$GITHUB_REPOSITORY" --source-digest "$GITHUB_SHA"
gh attestation verify "$archive" --repo "$GITHUB_REPOSITORY" --source-digest "$GITHUB_SHA" \
  --predicate-type https://cyclonedx.org/bom

# NuGet signs the uploaded archive after accepting it. Its payload must remain unchanged.
curl --fail --silent --show-error --retry 12 --retry-delay 15 --retry-all-errors \
  --max-time 30 --proto '=https' --output published.nupkg \
  "$NUGET_DOWNLOAD/permit/$RELEASE_TAG/permit.$RELEASE_TAG.nupkg"
dotnet nuget verify published.nupkg --all
unzip -q "$archive" -d built
unzip -q published.nupkg -d published
test -f published/.signature.p7s
diff --recursive --brief --exclude=.signature.p7s built published
