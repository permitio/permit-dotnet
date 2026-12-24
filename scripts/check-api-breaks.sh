#!/usr/bin/env bash
set -euo pipefail

# Compare the built library with the last 1.x release. api/breaks.txt must name an entry of the
# migration guide for each break. An argument replaces the released library, for a local 1.x build.
cd "$(dirname "$0")/.."
baseline=1.9.0
work=artifacts/api-breaks
old=${1:-$work/permit/$baseline/lib/net9.0/Permit.dll}
new=src/permit/bin/Release/net10.0/Permit.dll
rules=api/breaks.txt
guide=MIGRATION.md

mkdir -p "$work"
if [[ ! -f $old ]]; then
  dotnet package download "Permit@$baseline" --output "$work"
fi
echo '<Suppressions />' >"$work/breaks.xml"
# The tool reports no break when it writes them to a file, so its output only helps after an error.
if ! dotnet tool run apicompat --left "$old" --right "$new" \
  --enable-rule-cannot-change-parameter-name --generate-suppression-file \
  --suppression-output-file "$work/breaks.xml" >"$work/apicompat.log" 2>&1; then
  cat "$work/apicompat.log" >&2
  exit 1
fi

failed=false
problem() {
  echo "$1" >&2
  failed=true
}

ids=()
patterns=()
used=()
while read -r id pattern rest; do
  if [[ -z $id || $id == '#'* ]]; then continue; fi
  if [[ ! $id =~ ^DOTNET-2-[0-9]{2}$ || -z $pattern || -n $rest ]]; then
    problem "$rules needs lines such as 'DOTNET-2-20 T:Name', not '$id $pattern $rest'."
    continue
  fi
  if ! grep -Fq "$id" "$guide"; then
    problem "$rules names $id, which is not in $guide."
  fi
  ids+=("$id")
  patterns+=("$pattern")
  used+=(false)
done <"$rules"

count=0
while IFS= read -r target; do
  count=$((count + 1))
  known=false
  for i in "${!patterns[@]}"; do
    # shellcheck disable=SC2053 # The right side is a pattern.
    if [[ $target == ${patterns[i]} ]]; then
      known=true
      used[i]=true
    fi
  done
  if [[ $known == false ]]; then
    problem "$target is a break without an entry in $rules."
  fi
done < <(sed -n 's|.*<Target>\(.*\)</Target>.*|\1|p' "$work/breaks.xml")

for i in "${!patterns[@]}"; do
  if [[ ${used[i]} == false ]]; then
    problem "$rules allows ${patterns[i]} (${ids[i]}), but that is no break. Remove the line."
  fi
done

if [[ $failed == true ]]; then exit 1; fi
echo "$count breaks since 1.x, each with an entry of the migration guide."
