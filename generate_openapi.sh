#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")"
if [[ $# == 1 && $1 == --refresh ]]; then
  for spec in openapi.json pdp-openapi.json; do
    case "$spec" in
    openapi.json) url=https://api.permit.io/v2/openapi.json ;;
    pdp-openapi.json) url=https://pdp-api.permit.io/openapi.json ;;
    esac

    # Keep the paginated response for endpoints that can also return a plain array.
    curl --fail --silent --show-error --max-time 60 "$url" |
      jq -ef scripts/paginated-responses.jq >"$spec.tmp"
    mv "$spec.tmp" "$spec"
  done
elif [[ $# != 0 ]]; then
  echo 'Usage: ./generate_openapi.sh [--refresh]' >&2
  exit 1
fi

dotnet tool run nswag run nswag.json
dotnet tool run nswag run nswag-pdp.json

for client in src/permit/PermitOpenAPI.cs src/permit/PermitPDPOpenAPI.cs; do
  sed -f update_status_check.sed "$client" >"$client.tmp"
  mv "$client.tmp" "$client"
done

# Accept relationship tuples without an object ID. A nullable property would break callers.
models=src/permit/PermitOpenAPIModels.cs
sed '/"object_id"/s/Required\.DisallowNull/Required.Default/' "$models" >"$models.tmp"
mv "$models.tmp" "$models"
