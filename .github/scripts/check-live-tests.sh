#!/usr/bin/env bash
# check-live-tests.sh LEG REPORT.trx fails unless the live tests ran: every scenario class of the
# source tree has a passed scenario in the report, and no scenario of the report failed or was
# skipped. The leg cloud has no class with ContainerPdp in its name, the others none with CloudPdp.
set -euo pipefail

leg=${1:?Pass the leg.}
report=${2:?Pass the test report.}
if [[ ! -f $report ]]; then
  echo "::error::The live tests wrote no report."
  exit 1
fi
# A line for each scenario: its class and its outcome.
results=$(yq -p=xml -o=json '.TestRun.Results.UnitTestResult' "$report" |
  jq -r '[.] | flatten[] | select(. != null)
    | "\(.["+@testName"] | split(".")[1]) \(.["+@outcome"])"')
if [[ $leg == cloud ]]; then other=ContainerPdp; else other=CloudPdp; fi
shopt -s nullglob
expected=0
for source in tests/PermitLiveTests/*Scenarios.cs; do
  class=$(basename "$source" .cs)
  if [[ $class == *"$other"* ]]; then continue; fi
  expected=$((expected + 1))
  if ! grep -qx "$class Passed" <<<"$results"; then
    echo "::error::No scenario of $class passed."
    exit 1
  fi
done
if ((expected == 0)); then
  echo "::error::There are no live scenarios to run."
  exit 1
fi
if grep -v ' Passed$' <<<"$results"; then
  echo "::error::Not every live scenario passed."
  exit 1
fi
echo "All $expected scenario classes ran."
